using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace MarketFiyatlari
{
    /// ŞOK'un sitesindeki yiyecek reyonlarını, herkesin gördüğü sayfalardan okur. Üye girişi yapmaz, arama sayfasına (robots.txt'de kapalı) girmez.
    public sealed partial class SokCrawler : IMarketCrawler
    {
        public const string Agent = "PorsiyonBot";
        private const int PageSize = 20;
        private readonly HttpClient _http;
        private readonly CrawlOptions _options;
        private RobotsRules? _robots;

        public SokCrawler(HttpClient http, CrawlOptions options)
        {
            _http = http;
            _options = options;
        }

        public string Market => "ŞOK";
        public string Source => Market;
        public Uri Site => new(_options.SokUrl);
        public IReadOnlyList<string> Aisles { get; } = new[]
        {
            "meyve-ve-sebze-c-20", "et-ve-tavuk-ve-sarkuteri-c-160", "sut-ve-sut-urunleri-c-460", "yemeklik-malzemeler-c-1770",
            "kahvaltilik-c-890", "ekmek-ve-pastane-c-1250", "dondurulmus-urunler-c-1550"
        };

        public async Task PrepareAsync(CancellationToken ct)
        {
            using var response = await _http.GetAsync(new Uri(Site, "robots.txt"), ct);
            if (response.StatusCode == HttpStatusCode.NotFound) _robots = RobotsRules.Parse("", Agent);
            else if (!response.IsSuccessStatusCode) throw Refused(response);
            else _robots = RobotsRules.Parse(await response.Content.ReadAsStringAsync(ct), Agent);
        }

        public async Task<List<MarketProduct>> ReadAisleAsync(string aisle, CancellationToken ct)
        {
            var products = new Dictionary<string, MarketProduct>();
            var pages = 1;
            for (var page = 1; page <= Math.Min(pages, _options.MaxPagesPerAisle); page++)
            {
                var path = "/" + aisle + (page > 1 ? "?page=" + page : "");
                if (_robots?.Allows(path) != true) throw new MarketCrawlException($"{Market} robots.txt dosyası {path} sayfasını kapatmış.", TimeSpan.FromDays(1));

                await Task.Delay(TimeSpan.FromSeconds(_options.PauseSeconds), ct);
                using var response = await _http.GetAsync(new Uri(Site, path), ct);
                if (!response.IsSuccessStatusCode) throw Refused(response);

                var (found, total) = Parse(await response.Content.ReadAsStringAsync(ct), DateTime.UtcNow);
                if (page == 1 && found.Count == 0) throw new MarketCrawlException($"{Market} {aisle} sayfasında ürün bulunamadı, sayfa yapısı değişmiş olabilir.", TimeSpan.FromHours(6));
                var before = products.Count;
                foreach (var (id, product) in found) products[id] = product;
                if (products.Count == before) break;
                pages = (total + PageSize - 1) / PageSize;
            }
            return products.Values.ToList();
        }

        private MarketCrawlException Refused(HttpResponseMessage response) => response.StatusCode switch
        {
            HttpStatusCode.TooManyRequests => new($"{Market} daha yavaş istek istiyor.", response.Headers.RetryAfter?.Delta ?? TimeSpan.FromHours(1)),
            HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized => new($"{Market} otomatik okumayı reddetti ({(int)response.StatusCode}).", TimeSpan.FromDays(1)),
            _ => new($"{Market} {(int)response.StatusCode} yanıtı verdi.", TimeSpan.FromMinutes(30))
        };

        /// Ürün kartı: bağlantı (…-p-123), başlık ve "329,00₺ 265,00₺" gibi bir veya iki fiyat. İkinci fiyat indirimli olandır.
        public static (List<(string Id, MarketProduct Product)> Products, int Total) Parse(string html, DateTime now)
        {
            html = Comment().Replace(html, "");
            var list = new List<(string, MarketProduct)>();
            foreach (Match card in Card().Matches(html))
            {
                var body = card.Groups[2].Value;
                var title = Title().Match(body);
                if (!title.Success) continue;
                var prices = Price().Matches(Text(body.Remove(title.Index, title.Length))).Take(2)
                    .Select(m => decimal.Parse(m.Groups[1].Value.Replace(".", "") + "." + m.Groups[2].Value, CultureInfo.InvariantCulture)).ToList();
                if (prices.Count > 0 && prices[^1] > 0) list.Add((card.Groups[1].Value, new MarketProduct(Text(title.Groups[1].Value), "ŞOK", prices[^1], now)));
            }
            var total = Total().Match(Text(html));
            return (list, total.Success ? int.Parse(total.Groups[1].Value) : list.Count);
        }

        private static string Text(string html) => WebUtility.HtmlDecode(Tag().Replace(html, "")).Trim();

        [GeneratedRegex("<!--.*?-->|<script\\b.*?</script>", RegexOptions.Singleline)] private static partial Regex Comment();
        [GeneratedRegex("<a\\b[^>]*\\bhref=\"[^\"]*-p-(\\d+)\"[^>]*>(.*?)</a>", RegexOptions.Singleline)] private static partial Regex Card();
        [GeneratedRegex("<h2\\b[^>]*>(.*?)</h2>", RegexOptions.Singleline)] private static partial Regex Title();
        [GeneratedRegex(@"(\d{1,3}(?:\.\d{3})+|\d+),(\d{2})\s*₺")] private static partial Regex Price();
        [GeneratedRegex(@"(\d+)\s*adet ürün")] private static partial Regex Total();
        [GeneratedRegex("<[^>]+>")] private static partial Regex Tag();
    }
}
