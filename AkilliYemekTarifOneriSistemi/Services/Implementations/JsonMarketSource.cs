using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using AkilliYemekTarifOneriSistemi.Domain;
using Microsoft.Extensions.Options;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    /// Market fiyatı veren servis. Alan adları yanıttaki yerdir, iç içe alanlar noktayla yazılır (data.items).
    public sealed class MarketSourceOptions
    {
        public string Label { get; set; } = "";
        public string Link { get; set; } = "";
        public string Url { get; set; } = "";
        public string Body { get; set; } = "";
        public string KeyHeader { get; set; } = "Authorization";
        public string Key { get; set; } = "";
        public string Items { get; set; } = "";
        public string Name { get; set; } = "name";
        public string Offers { get; set; } = "";
        public string Market { get; set; } = "market";
        public string Price { get; set; } = "price";
        public string Date { get; set; } = "";
        public double RefreshHours { get; set; } = 6;
        public double PauseSeconds { get; set; } = 1;
        public int DailyLimit { get; set; } = 600;
        public bool Enabled => Url.Contains("{q}") || Body.Contains("{q}");
    }

    public sealed class MarketSourceException(string message, TimeSpan wait) : Exception(message)
    {
        public TimeSpan Wait { get; } = wait;
    }

    public interface IMarketSource
    {
        MarketSourceOptions Options { get; }
        Task<List<StoreProduct>> SearchAsync(string query, CancellationToken ct);
    }

    public class JsonMarketSource : IMarketSource
    {
        private readonly HttpClient _http;
        private readonly ILogger<JsonMarketSource> _logger;
        public MarketSourceOptions Options { get; }

        public JsonMarketSource(HttpClient http, IOptions<MarketSourceOptions> options, ILogger<JsonMarketSource> logger)
        {
            _http = http;
            _logger = logger;
            Options = options.Value;
        }

        public async Task<List<StoreProduct>> SearchAsync(string query, CancellationToken ct)
        {
            using var request = new HttpRequestMessage(Options.Body.Length > 0 ? HttpMethod.Post : HttpMethod.Get, Options.Url.Replace("{q}", Uri.EscapeDataString(query)));
            if (Options.Body.Length > 0)
                request.Content = new StringContent(Options.Body.Replace("{q}", JsonEncodedText.Encode(query).ToString()), Encoding.UTF8, "application/json");
            if (Options.Key.Length > 0) request.Headers.TryAddWithoutValidation(Options.KeyHeader, Options.Key);

            using var response = await _http.SendAsync(request, ct);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.PaymentRequired)
                throw new MarketSourceException($"Kaynak anahtarı kabul etmedi ({(int)response.StatusCode}).", TimeSpan.FromHours(1));
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new MarketSourceException("Kaynağın istek sınırı doldu.", response.Headers.RetryAfter?.Delta ?? TimeSpan.FromMinutes(15));
            if (response.StatusCode == HttpStatusCode.NotFound) return new();
            if (!response.IsSuccessStatusCode) throw new MarketSourceException($"Kaynak {(int)response.StatusCode} yanıtı verdi.", TimeSpan.FromMinutes(5));

            var json = await response.Content.ReadAsStringAsync(ct);
            var products = Read(json, Options, DateTime.UtcNow, out var rows);
            if (rows > 0 && products.Count == 0)
                _logger.LogWarning("Kaynaktan {Rows} satır geldi ama hiçbiri okunamadı. Prices:Market altındaki alan adlarını kontrol et. İlk satır: {Sample}",
                    rows, json.Length > 600 ? json[..600] : json);
            return products;
        }

        public static List<StoreProduct> Read(string json, MarketSourceOptions o, DateTime now, out int rows)
        {
            using var doc = JsonDocument.Parse(json);
            var result = new List<StoreProduct>();
            rows = 0;
            foreach (var item in Each(At(doc.RootElement, o.Items)))
            {
                rows++;
                // Ad ile paket ayrı alanlardaysa virgülle yazılıp birleştirilir.
                var name = string.Join(' ', o.Name.Split(',').Select(p => Text(At(item, p.Trim()))).Where(t => t.Length > 0));
                foreach (var offer in o.Offers.Length > 0 ? Each(At(item, o.Offers)) : new[] { item })
                {
                    JsonElement? Field(string path) => path.Length == 0 ? null : At(offer, path) ?? At(item, path);
                    var seen = DateTimeOffset.TryParse(Text(Field(o.Date)), CultureInfo.GetCultureInfo("tr-TR"), DateTimeStyles.AssumeUniversal, out var d) && d.UtcDateTime <= now ? d.UtcDateTime : now;
                    if (name.Length > 0 && MarketNames.Of(Text(Field(o.Market))) is { } market && Money(Text(Field(o.Price))) is > 0 and < 100_000 and var price)
                        result.Add(new StoreProduct(name, market, price, seen));
                }
            }
            return result;
        }

        private static JsonElement? At(JsonElement from, string path)
        {
            JsonElement? now = from;
            foreach (var part in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
                now = now is { ValueKind: JsonValueKind.Object } o && o.TryGetProperty(part, out var next) ? next : null;
            return now;
        }

        private static IEnumerable<JsonElement> Each(JsonElement? e) => e?.ValueKind switch
        {
            JsonValueKind.Array => e.Value.EnumerateArray(),
            JsonValueKind.Object => new[] { e.Value },
            _ => Array.Empty<JsonElement>()
        };

        private static string Text(JsonElement? e) => e?.ValueKind switch
        {
            JsonValueKind.String => e.Value.GetString()!.Trim(),
            JsonValueKind.Number => e.Value.GetRawText(),
            _ => ""
        };

        /// 42.5, "42,50 ₺" ve "1.249,90" yazımlarını okur.
        public static decimal? Money(string text)
        {
            var t = new string(text.Where(c => char.IsDigit(c) || c is '.' or ',').ToArray());
            if (t.Contains(',')) t = t.Replace(".", "").Replace(',', '.');
            return decimal.TryParse(t, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v) ? Math.Round(v, 2) : null;
        }
    }
}
