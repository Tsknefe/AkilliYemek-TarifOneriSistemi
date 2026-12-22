using System.Collections.Concurrent;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using MarketFiyatlari;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Services
{
    /// Done / Total: şu anki okumada biten ve toplam reyon.
    public sealed record FeedStatus(IReadOnlyList<(string Market, string Source, Uri Site)> Sources, bool Working, int Done, int Total, bool Failed);

    public interface IMarketPriceFeed
    {
        FeedStatus Status { get; }
    }

    /// MarketFiyatlari modülündeki toplayıcıları düzenli çalıştırır, bulduğu ürünleri tarif malzemeleriyle eşleştirip kaydeder.
    public class MarketPriceFeed : BackgroundService, IMarketPriceFeed
    {
        public const string Owner = "kaynak";
        private readonly IServiceScopeFactory _scopes;
        private readonly CrawlOptions _options;
        private readonly ILogger<MarketPriceFeed> _logger;
        private readonly IReadOnlyList<IMarketCrawler> _crawlers;
        private readonly IReadOnlyList<(string, string, Uri)> _sources;
        private readonly ConcurrentDictionary<string, (bool Working, int Done, int Total, bool Failed)> _progress = new();

        public FeedStatus Status
        {
            get
            {
                var all = _progress.Values.ToList();
                return new(_sources, all.Any(p => p.Working), all.Sum(p => p.Done), all.Sum(p => p.Total), all.Any(p => p.Failed));
            }
        }

        public MarketPriceFeed(IServiceScopeFactory scopes, IEnumerable<IMarketCrawler> crawlers, CrawlOptions options, ILogger<MarketPriceFeed> logger)
        {
            _scopes = scopes;
            _options = options;
            _logger = logger;
            _crawlers = options.Enabled ? crawlers.ToList() : Array.Empty<IMarketCrawler>();
            _sources = _crawlers.Select(c => (c.Market, c.Source, c.Site)).ToList();
        }

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            if (_crawlers.Count == 0) return;
            await RemoveClosedAsync(stop);
            await Task.WhenAll(_crawlers.Select(c => RunAsync(c, stop)));
        }

        /// Kapatılan bir kaynağın fiyatları ekranda kalmaz.
        private async Task RemoveClosedAsync(CancellationToken stop)
        {
            using var scope = _scopes.CreateScope();
            var open = _crawlers.Select(c => c.Market).ToList();
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().MarketPrices
                .Where(p => p.UserId == Owner && !open.Contains(p.Market)).ExecuteDeleteAsync(stop);
        }

        private async Task RunAsync(IMarketCrawler crawler, CancellationToken stop)
        {
            try
            {
                var every = TimeSpan.FromHours(Math.Max(1, _options.RefreshHours));
                var wait = await LastAsync(crawler.Market, stop) + every - DateTime.UtcNow ?? TimeSpan.Zero;
                while (true)
                {
                    if (wait > TimeSpan.Zero) await Task.Delay(wait, stop);
                    wait = await CrawlAsync(crawler, stop) ?? every;
                }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        }

        private async Task<DateTime?> LastAsync(string market, CancellationToken stop)
        {
            using var scope = _scopes.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().MarketPrices
                .Where(p => p.UserId == Owner && p.Market == market).MaxAsync(p => (DateTime?)p.SeenAt, stop);
        }

        /// Sorun çıkarsa yeniden denemeden önce beklenecek süreyi verir, o ana kadar okunan reyonları kaydeder. Uygulama kapanırsa kayıt yapılmaz, açılışta baştan okunur.
        private async Task<TimeSpan?> CrawlAsync(IMarketCrawler crawler, CancellationToken stop)
        {
            var done = 0;
            void Report(bool working, bool failed = false) => _progress[crawler.Market] = (working, done, crawler.Aisles.Count, failed);
            var products = new List<MarketProduct>();
            Report(true);
            _logger.LogInformation("{Market} fiyatları okunuyor.", crawler.Market);
            try
            {
                await crawler.PrepareAsync(stop);
                foreach (var aisle in crawler.Aisles)
                {
                    products.AddRange(await crawler.ReadAisleAsync(aisle, stop));
                    done++;
                    Report(true);
                }
                var matched = await SaveAsync(crawler.Market, products, stop);
                await RemoveOldAsync(crawler.Market, matched, stop);
                Report(false);
                _logger.LogInformation("{Market}: {Products} ürün okundu, {Matched} malzemenin fiyatı bulundu.", crawler.Market, products.Count, matched.Count);
                return null;
            }
            catch (Exception ex) when (ex is MarketCrawlException or HttpRequestException or DbUpdateException || ex is TaskCanceledException && !stop.IsCancellationRequested)
            {
                var wait = ex is MarketCrawlException crawl ? crawl.Wait : TimeSpan.FromMinutes(15);
                if (ex is not DbUpdateException && products.Count > 0) await SaveAsync(crawler.Market, products, stop);
                Report(false, true);
                _logger.LogWarning("{Market} fiyatları tamamlanamadı: {Message} {Hours:0.#} saat sonra yeniden denenecek.", crawler.Market, ex.Message, wait.TotalHours);
                return wait;
            }
        }

        private async Task<List<int>> SaveAsync(string market, List<MarketProduct> products, CancellationToken stop)
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var ingredients = await db.Ingredients.AsNoTracking().Where(i => db.RecipeIngredients.Any(r => r.IngredientId == i.Id)).Select(i => new { i.Id, i.Name }).ToListAsync(stop);
            var rows = await db.MarketPrices.Where(p => p.UserId == Owner && p.Market == market).ToDictionaryAsync(p => p.IngredientId, stop);
            var shelf = new Shelf(products);
            var matched = new List<int>();
            foreach (var i in ingredients)
            {
                if (ProductMatcher.Pick(i.Name, shelf) is not { } best) continue;
                if (!rows.TryGetValue(i.Id, out var row)) db.MarketPrices.Add(row = new MarketPrice { UserId = Owner, IngredientId = i.Id, Market = market });
                var name = best.Product.Name.Length > 40 ? best.Product.Name[..39].TrimEnd() + "…" : best.Product.Name;
                (row.Price, row.PackGrams, row.PackText, row.ByWeight, row.SeenAt) = (best.Product.Price, best.Pack.Grams, name, best.Pack.ByWeight, best.Product.SeenAt);
                matched.Add(i.Id);
            }
            await db.SaveChangesAsync(stop);
            return matched;
        }

        /// Bu okumada artık görünmeyen ürünlerin fiyatı silinir.
        private async Task RemoveOldAsync(string market, List<int> matched, CancellationToken stop)
        {
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().MarketPrices
                .Where(p => p.UserId == Owner && p.Market == market && !matched.Contains(p.IngredientId)).ExecuteDeleteAsync(stop);
        }
    }
}
