using System.Collections.Concurrent;
using System.Text.Json;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AkilliYemekTarifOneriSistemi.Services
{
    public interface IMarketPriceFeed
    {
        MarketSourceOptions Source { get; }

        /// Süresi geçmiş fiyatları sıranın önüne alır ve kaç malzemenin beklediğini söyler.
        int Request(IEnumerable<int> ingredientIds);
    }

    /// Market fiyatlarını kendiliğinden çeker: tariflerde geçen bütün malzemeleri düzenli aralıklarla, sayfada açılanları hemen yeniler.
    public class MarketPriceFeed : BackgroundService, IMarketPriceFeed
    {
        public const string Owner = "kaynak";
        private static readonly TimeSpan Retry = TimeSpan.FromMinutes(15);
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<MarketPriceFeed> _logger;
        private readonly ConcurrentDictionary<int, DateTime> _due = new();
        private readonly ConcurrentQueue<int> _first = new();
        private readonly SemaphoreSlim _signal = new(0);
        private (DateTime Day, int Count) _used;
        private DateTime _pausedUntil;
        public MarketSourceOptions Source { get; }

        public MarketPriceFeed(IServiceScopeFactory scopes, IOptions<MarketSourceOptions> options, ILogger<MarketPriceFeed> logger)
        {
            _scopes = scopes;
            _logger = logger;
            Source = options.Value;
        }

        private TimeSpan Every => TimeSpan.FromHours(Math.Max(0.25, Source.RefreshHours));
        private bool CanAsk => DateTime.UtcNow >= _pausedUntil && !(_used.Day == DateTime.UtcNow.Date && _used.Count >= Source.DailyLimit);

        public int Request(IEnumerable<int> ingredientIds)
        {
            if (!Source.Enabled || !CanAsk) return 0;
            var now = DateTime.UtcNow;
            var waiting = ingredientIds.Where(id => _due.TryGetValue(id, out var due) && due <= now).ToList();
            foreach (var id in waiting.Where(id => !_first.Contains(id))) _first.Enqueue(id);
            if (waiting.Count > 0 && _signal.CurrentCount == 0) _signal.Release();
            return waiting.Count;
        }

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            if (!Source.Enabled)
            {
                _logger.LogInformation("Market fiyat kaynağı tanımlı değil, yalnızca hal fiyatları gösterilecek. Ayarı README anlatıyor.");
                return;
            }
            try
            {
                await LoadAsync(stop);
                while (!stop.IsCancellationRequested)
                {
                    if (CanAsk && Next() is { } id)
                    {
                        await RefreshAsync(id, stop);
                        await Task.Delay(TimeSpan.FromSeconds(Source.PauseSeconds), stop);
                        continue;
                    }
                    if (await _signal.WaitAsync(TimeSpan.FromMinutes(1), stop)) continue;
                    await LoadAsync(stop);
                }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        }

        private int? Next()
        {
            var now = DateTime.UtcNow;
            while (_first.TryDequeue(out var asked)) if (_due.TryGetValue(asked, out var due) && due <= now) return asked;
            var oldest = _due.Where(d => d.Value <= now).OrderBy(d => d.Value).Select(d => (int?)d.Key).FirstOrDefault();
            return oldest;
        }

        /// Tariflere yeni giren malzemeleri sıraya ekler. Açılışta, süresi dolmamış fiyatlar yeniden istenmez.
        private async Task LoadAsync(CancellationToken stop)
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var items = await db.Ingredients.AsNoTracking().Where(i => db.RecipeIngredients.Any(r => r.IngredientId == i.Id)).Select(i => new
            {
                i.Id, i.Name,
                Last = db.MarketPrices.Where(p => p.IngredientId == i.Id && p.UserId == Owner).Max(p => (DateTime?)p.SeenAt)
            }).ToListAsync(stop);
            foreach (var i in items.Where(i => ProductMatcher.QueryFor(i.Name) != null))
                _due.TryAdd(i.Id, i.Last?.Add(Every) ?? DateTime.MinValue);
        }

        private async Task RefreshAsync(int id, CancellationToken stop)
        {
            _due[id] = DateTime.UtcNow + Retry;
            _used = _used.Day == DateTime.UtcNow.Date ? (_used.Day, _used.Count + 1) : (DateTime.UtcNow.Date, 1);
            try
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var name = await db.Ingredients.Where(i => i.Id == id).Select(i => i.Name).FirstOrDefaultAsync(stop);
                if (name == null) { _due.TryRemove(id, out _); return; }

                var products = await scope.ServiceProvider.GetRequiredService<IMarketSource>().SearchAsync(ProductMatcher.QueryFor(name)!, stop);
                var picked = ProductMatcher.Pick(name, products);
                if (picked.Count > 0) await SaveAsync(db, id, picked, stop);
                _due[id] = DateTime.UtcNow + Every;
            }
            catch (MarketSourceException ex)
            {
                _pausedUntil = DateTime.UtcNow + ex.Wait;
                _logger.LogWarning("Market fiyatları alınamadı: {Message} {Minutes} dakika sonra yeniden denenecek.", ex.Message, Math.Ceiling(ex.Wait.TotalMinutes));
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or DbUpdateException || ex is TaskCanceledException && !stop.IsCancellationRequested)
            {
                _logger.LogWarning("Market fiyatları alınamadı: {Message}", ex.Message);
            }
        }

        private static async Task SaveAsync(ApplicationDbContext db, int id, List<(StoreProduct Product, Pack Pack)> picked, CancellationToken stop)
        {
            var old = await db.MarketPrices.Where(p => p.IngredientId == id && p.UserId == Owner).ToListAsync(stop);
            db.MarketPrices.RemoveRange(old.Where(o => picked.All(p => p.Product.Market != o.Market)));
            foreach (var (product, pack) in picked)
            {
                var row = old.FirstOrDefault(o => o.Market == product.Market);
                if (row == null) db.MarketPrices.Add(row = new MarketPrice { UserId = Owner, IngredientId = id, Market = product.Market });
                var name = product.Name.Length > 40 ? product.Name[..39].TrimEnd() + "…" : product.Name;
                (row.Price, row.PackGrams, row.PackText, row.ByWeight, row.SeenAt) = (product.Price, pack.Grams, name, pack.ByWeight, product.SeenAt);
            }
            await db.SaveChangesAsync(stop);
        }
    }
}
