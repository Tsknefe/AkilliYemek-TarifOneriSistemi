using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MarketFiyatlari
{
    /// hepsihal.com'un açık API'sindeki market tablosu. Bütün zincirler tek yanıtta gelir, bu yüzden okuyucular aynı yanıtı paylaşır.
    public sealed partial class HepsiHalBoard(HttpClient http, CrawlOptions options)
    {
        private static readonly TimeSpan Keep = TimeSpan.FromMinutes(10);
        private readonly SemaphoreSlim _gate = new(1, 1);
        private ILookup<string, MarketProduct>? _products;
        private DateTime _readAt;

        public Uri Site => new(options.HepsiHalUrl);

        public async Task<ILookup<string, MarketProduct>> ReadAsync(CancellationToken ct)
        {
            await _gate.WaitAsync(ct);
            try
            {
                if (_products != null && DateTime.UtcNow - _readAt < Keep) return _products;
                using var response = await http.GetAsync(new Uri(Site, "/api/v1/prices/retail-board"), ct);
                if (!response.IsSuccessStatusCode) throw new MarketCrawlException($"HepsiHal {(int)response.StatusCode} yanıtı verdi.", response.StatusCode switch
                {
                    HttpStatusCode.TooManyRequests => response.Headers.RetryAfter?.Delta ?? TimeSpan.FromHours(1),
                    HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized => TimeSpan.FromDays(1),
                    _ => TimeSpan.FromMinutes(30)
                });
                _products = Parse(await response.Content.ReadAsStringAsync(ct), DateTime.UtcNow);
                _readAt = DateTime.UtcNow;
                return _products;
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
            {
                throw new MarketCrawlException("HepsiHal yanıtı okunamadı, biçimi değişmiş olabilir.", TimeSpan.FromHours(6));
            }
            finally { _gate.Release(); }
        }

        /// Tabloda birim fiyat (kilo, litre, adet) yazar, paket fiyatı ürün adındaki miktarla hesaplanır. Miktarı kesin olmayan ürün atlanır.
        public static ILookup<string, MarketProduct> Parse(string json, DateTime now)
        {
            using var doc = JsonDocument.Parse(json);
            var list = new List<(string Chain, MarketProduct Product)>();
            foreach (var row in doc.RootElement.GetProperty("items").EnumerateArray().SelectMany(i => i.GetProperty("chains").EnumerateArray()))
            {
                var name = row.GetProperty("productNameRaw").GetString() ?? "";
                var chain = row.GetProperty("chainSlug").GetString() ?? "";
                var unitPrice = decimal.Parse(row.GetProperty("price").GetString()!, CultureInfo.InvariantCulture);
                if (Amount(name, row.GetProperty("unit").GetString(), row.GetProperty("variant")) is not { } amount || unitPrice <= 0) continue;

                // Kaynak yalnızca günü verir: bugünse okuma saati, değilse o günün ortası yazılır.
                var day = DateTime.ParseExact(row.GetProperty("recordedDate").GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                var seen = day >= now.AddHours(3).Date ? now : DateTime.SpecifyKind(day.AddHours(9), DateTimeKind.Utc);
                list.Add((chain, new MarketProduct(name, chain, Math.Round(unitPrice * amount, 2, MidpointRounding.AwayFromZero), seen)));
            }
            return list.ToLookup(x => x.Chain, x => x.Product);
        }

        private static decimal? Amount(string name, string? unit, JsonElement variant)
        {
            decimal N(string s) => decimal.Parse(s.Replace(',', '.'), CultureInfo.InvariantCulture);
            if (unit == "adet") return Count().Matches(name) is { Count: 1 } c ? N(c[0].Groups[1].Value) : null;
            if (unit is not ("kg" or "litre") || Times().IsMatch(name)) return null;

            var sizes = Size().Matches(name);
            var given = variant.GetProperty("packageAmount");
            if (given.ValueKind != JsonValueKind.Number) return sizes.Count == 0 && !name.Any(char.IsDigit) ? 1 : null;
            if (sizes.Count != 1 || variant.GetProperty("packageUnit").GetString() != unit) return null;
            var inName = N(sizes[0].Groups[1].Value) * (sizes[0].Groups[2].Value.ToLowerInvariant() is "kg" or "lt" or "l" ? 1 : 0.001m);
            return Math.Abs(inName - given.GetDecimal()) <= 0.001m ? inName : null;
        }

        [GeneratedRegex(@"(?<![\d.,])(\d+(?:[.,]\d+)?)\s*(kg|gr|g|lt|l|ml)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex Size();
        [GeneratedRegex(@"(?<![\d.,])(\d+)\s*(?:adet\b|['’]?\s*l[iıuü]\b)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex Count();
        [GeneratedRegex(@"\d\s*[x×*]\s*\d|\d\s*['’]?\s*l[iıuü]\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex Times();
    }

    /// Tablodaki tek bir zincir.
    public sealed class HepsiHalCrawler(HepsiHalBoard board, string slug, string market) : IMarketCrawler
    {
        /// ŞOK'u SokCrawler daha çok ürünle okuduğu için burada yoktur.
        public static readonly (string Slug, string Market)[] Chains = { ("a101", "A101"), ("bim", "BİM"), ("carrefour", "CarrefourSA"), ("migros", "Migros"), ("tarim_kredi", "Tarım Kredi") };

        public string Market => market;
        public string Source => "HepsiHal";
        public Uri Site => board.Site;
        public IReadOnlyList<string> Aisles { get; } = new[] { slug };

        public Task PrepareAsync(CancellationToken ct) => Task.CompletedTask;

        public async Task<List<MarketProduct>> ReadAisleAsync(string aisle, CancellationToken ct)
        {
            var found = (await board.ReadAsync(ct))[aisle].Select(p => p with { Market = market }).ToList();
            return found.Count > 0 ? found : throw new MarketCrawlException($"HepsiHal yanıtında {market} fiyatı yok.", TimeSpan.FromHours(6));
        }
    }
}
