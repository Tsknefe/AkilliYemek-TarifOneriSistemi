using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using MarketFiyatlari;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Services
{
    /// Done / Total: şu anki okumada biten ve toplam reyon.
    public sealed record FeedStatus(IReadOnlyList<(string Market, Uri Site)> Sources, bool Working, int Done, int Total, bool Failed);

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
        public FeedStatus Status { get; private set; }

        public MarketPriceFeed(IServiceScopeFactory scopes, IEnumerable<IMarketCrawler> crawlers, CrawlOptions options, ILogger<MarketPriceFeed> logger)
        {
            _scopes = scopes;
            _options = options;
            _logger = logger;
            _crawlers = options.Enabled ? crawlers.ToList() : Array.Empty<IMarketCrawler>();
            Status = new(_crawlers.Select(c => (c.Market, c.Site)).ToList(), false, 0, 0, false);
        }

        protected override Task ExecuteAsync(CancellationToken stop) => Task.WhenAll(_crawlers.Select(c => RunAsync(c, stop)));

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
            var start = DateTime.UtcNow;
            var products = new List<MarketProduct>();
            Status = Status with { Working = true, Done = 0, Total = crawler.Aisles.Count, Failed = false };
            _logger.LogInformation("{Market} fiyatları okunuyor.", crawler.Market);
            try
            {
                await crawler.PrepareAsync(stop);
                foreach (var aisle in crawler.Aisles)
                {
                    products.AddRange(await crawler.ReadAisleAsync(aisle, stop));
                    Status = Status with { Done = Status.Done + 1 };
                }
                var matched = await SaveAsync(crawler.Market, products, stop);
                await RemoveOldAsync(crawler.Market, start, stop);
                _logger.LogInformation("{Market}: {Products} ürün okundu, {Matched} malzemenin fiyatı bulundu.", crawler.Market, products.Count, matched);
                return null;
            }
            catch (Exception ex) when (ex is MarketCrawlException or HttpRequestException or DbUpdateException || ex is TaskCanceledException && !stop.IsCancellationRequested)
            {
                var wait = ex is MarketCrawlException crawl ? crawl.Wait : TimeSpan.FromMinutes(15);
                Status = Status with { Failed = true };
                if (ex is not DbUpdateException && products.Count > 0) await SaveAsync(crawler.Market, products, stop);
                _logger.LogWarning("{Market} fiyatları tamamlanamadı: {Message} {Hours:0.#} saat sonra yeniden denenecek.", crawler.Market, ex.Message, wait.TotalHours);
                return wait;
            }
            finally
            {
                Status = Status with { Working = false };
            }
        }

        private async Task<int> SaveAsync(string market, List<MarketProduct> products, CancellationToken stop)
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var ingredients = await db.Ingredients.AsNoTracking().Where(i => db.RecipeIngredients.Any(r => r.IngredientId == i.Id)).Select(i => new { i.Id, i.Name }).ToListAsync(stop);
            var rows = await db.MarketPrices.Where(p => p.UserId == Owner && p.Market == market).ToDictionaryAsync(p => p.IngredientId, stop);
            var shelf = new Shelf(products);
            var matched = 0;
            foreach (var i in ingredients)
            {
                if (ProductMatcher.Pick(i.Name, shelf) is not { } best) continue;
                if (!rows.TryGetValue(i.Id, out var row)) db.MarketPrices.Add(row = new MarketPrice { UserId = Owner, IngredientId = i.Id, Market = market });
                var name = best.Product.Name.Length > 40 ? best.Product.Name[..39].TrimEnd() + "…" : best.Product.Name;
                (row.Price, row.PackGrams, row.PackText, row.ByWeight, row.SeenAt) = (best.Product.Price, best.Pack.Grams, name, best.Pack.ByWeight, best.Product.SeenAt);
                matched++;
            }
            await db.SaveChangesAsync(stop);
            return matched;
        }

        /// Bu okumada artık görünmeyen ürünlerin fiyatı silinir.
        private async Task RemoveOldAsync(string market, DateTime start, CancellationToken stop)
        {
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().MarketPrices
                .Where(p => p.UserId == Owner && p.Market == market && p.SeenAt < start).ExecuteDeleteAsync(stop);
        }
    }
}
