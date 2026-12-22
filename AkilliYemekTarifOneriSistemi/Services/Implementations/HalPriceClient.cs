using System.Text.Json;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    /// İzmir Büyükşehir Belediyesi açık veri servisi (CC BY 4.0). Toptancı hal fiyatıdır, market rafındaki fiyat daha yüksek olur.
    public class HalPriceClient : IHalPriceClient
    {
        // katalog adı=haldeki adlar (fiyatların ortası alınır)
        private const string Names = """
Domates=DOMATES SALKIM,DOMATES SERA
Cherry domates=DOMATES CHERRY
Salatalık=SALATALIK
Soğan=SOĞAN KURU
Taze soğan=SOĞAN TAZE
Sarımsak=SARIMSAK KURU
Patates=PATATES DİĞER
Havuç=HAVUÇ
Biber=BİBER SİVRİ,BİBER ÇARLİSTON
Kapya biber=BİBER KIRMIZI
Dolmalık biber=BİBER DOLMA
Patlıcan=PATLICAN UZUN,PATLICAN TOPAN
Kabak=KABAK TAZE
Balkabağı=KABAK BAL
Ispanak=ISPANAK
Pazı=PAZI
Semizotu=SEMIZ OTU
Marul=MARUL,MARUL KIVIRCIK
Roka=Y.ROKA
Maydanoz=Y.MAYDONOZ
Dereotu=Y.DEREOTU
Taze nane=Y.NANE
Brokoli=BROKOLI
Karnabahar=KARNABAHAR
Lahana=LAHANA BEYAZ
Pırasa=PIRASA
Kereviz=KEREVIZ
Taze fasulye=FASULYE AYSE,FASULYE CALI
Mantar=MANTAR
Turp=TURP KIRMIZI
Pancar=PANCAR
Avokado=AVAKADO
Limon=LİMON DİĞER,LİMON LAMAS
Elma=ELMA STARKING,ELMA GOLDEN
Muz=MUZ YERLI
Portakal=PORTAKAL
Çilek=CILEK
Üzüm=ÜZÜM BEYAZ,ÜZÜM SİYAH
Armut=ARMUT DEVECI,ARMUT DİĞER
Ayva=AYVA
Nar=NAR
Zencefil=ZENCEFİL
""";

        private static readonly Dictionary<string, HashSet<string>> Map = Names.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim().Split('=')).ToDictionary(p => p[0], p => p[1].Split(',').Select(Key).ToHashSet());

        private static readonly TimeSpan PageWait = TimeSpan.FromSeconds(4);
        private readonly HttpClient _http;
        private readonly IMemoryCache _cache;
        private readonly ILogger<HalPriceClient> _logger;

        public HalPriceClient(HttpClient http, IMemoryCache cache, ILogger<HalPriceClient> logger)
        {
            _http = http;
            _cache = cache;
            _logger = logger;
        }

        public async Task<HalBulletin> GetAsync()
        {
            if (_cache.TryGetValue("hal", out HalBulletin? hit)) return hit!;

            // Yavaş bağlantıda sayfa bekletilmez. İstek arkada sürer, fiyatlar sonraki açılışta görünür.
            var loading = _cache.GetOrCreate("hal-istek", e => { e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2); return new Lazy<Task<HalBulletin>>(LoadAsync); })!.Value;
            return await Task.WhenAny(loading, Task.Delay(PageWait)) == loading ? await loading : HalBulletin.Empty;
        }

        private async Task<HalBulletin> LoadAsync()
        {
            var result = HalBulletin.Empty;
            try
            {
                // Hafta sonu ve tatilde bülten çıkmaz, en yakın güne geri gidilir.
                for (var back = 0; back < 6 && result.PerKg.Count == 0; back++)
                {
                    using var response = await _http.GetAsync($"api/ibb/halfiyatlari/sebzemeyve/{DateTime.Today.AddDays(-back):yyyy-MM-dd}");
                    if (response.IsSuccessStatusCode) result = Parse(await response.Content.ReadAsStringAsync());
                    else if ((int)response.StatusCode is 429 or >= 500) break;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
            {
                _logger.LogWarning("Hal fiyatları alınamadı: {Message}", ex.Message);
            }
            _cache.Set("hal", result, result.PerKg.Count > 0 ? TimeSpan.FromHours(6) : TimeSpan.FromMinutes(2));
            _cache.Remove("hal-istek");
            return result;
        }

        public static HalBulletin Parse(string json)
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object
                || !doc.RootElement.TryGetProperty("HalFiyatListesi", out var list) || list.ValueKind != JsonValueKind.Array) return HalBulletin.Empty;

            var rows = list.EnumerateArray().Select(r => (
                Name: Key(r.GetProperty("MalAdi").GetString() ?? ""),
                Unit: Key(r.GetProperty("Birim").GetString() ?? ""),
                Price: r.GetProperty("OrtalamaUcret").GetDouble())).Where(r => r.Price > 0).ToList();

            var prices = new Dictionary<string, double>();
            foreach (var (name, aliases) in Map)
            {
                var item = IngredientCatalog.Items.First(i => i.Name == name);
                var perKg = rows.Where(r => aliases.Contains(r.Name)).Select(r => r.Unit switch
                {
                    "kg" => r.Price,
                    "bag" => r.Price / 60 * 1000,
                    "adet" when item.PieceGrams > 0 => r.Price / item.PieceGrams.Value * 1000,
                    "adet" when name is "Pazı" or "Semizotu" => r.Price / 400 * 1000,
                    _ => 0
                }).Where(p => p > 0).ToList();
                if (perKg.Count > 0) prices[name] = perKg.Average();
            }
            return new HalBulletin(doc.RootElement.GetProperty("BultenTarihi").GetDateTime().Date, prices);
        }

        private static string Key(string value) => TurkishText.Fold(value.Replace('I', 'İ'));
    }
}
