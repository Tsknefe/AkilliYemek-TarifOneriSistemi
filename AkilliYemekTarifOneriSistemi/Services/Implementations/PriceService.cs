using System.Globalization;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public class PriceService : IPriceService
    {
        public const int FreshDays = 30;
        private readonly ApplicationDbContext _context;
        private readonly IHalPriceClient _hal;

        public PriceService(ApplicationDbContext context, IHalPriceClient hal)
        {
            _context = context;
            _hal = hal;
        }

        public async Task<List<Offer>> GetOffersAsync(IReadOnlyCollection<int> ingredientIds)
        {
            var since = DateTime.UtcNow.AddDays(-FreshDays);
            var rows = await _context.MarketPrices.AsNoTracking()
                .Where(p => ingredientIds.Contains(p.IngredientId) && p.SeenAt >= since).ToListAsync();

            // Aynı markette birden çok kişi fiyat girdiyse en yenisi geçerlidir.
            return rows.GroupBy(p => (p.IngredientId, p.Market)).Select(g => g.MaxBy(p => p.SeenAt)!)
                .Select(p => new Offer(p.IngredientId, p.Market, p.Price, p.PackGrams, p.ByWeight, p.SeenAt)).ToList();
        }

        public async Task<ShoppingPrices> ForShoppingAsync(IReadOnlyCollection<ShoppingListItem> items)
        {
            var needs = items.Where(i => i.TotalGrams > 0).Select(i => new Need(i.IngredientId, i.TotalGrams)).ToList();
            var offers = await GetOffersAsync(needs.Select(n => n.IngredientId).ToList());
            var hal = await _hal.GetAsync();

            var single = Baskets.Best(needs, offers, 1);
            var pair = Baskets.Best(needs, offers, 2);
            if (pair is { Markets.Count: < 2 }) pair = null;

            // İki marketin kazancı, tek markette de fiyatı bilinen malzemeler üzerinden ölçülür.
            decimal saving = 0;
            if (single != null && pair != null)
            {
                var same = single.Lines.Select(l => l.IngredientId).ToHashSet();
                saving = single.Total - pair.Lines.Where(l => same.Contains(l.IngredientId)).Sum(l => l.Cost);
            }
            return new ShoppingPrices(offers.ToLookup(o => o.IngredientId), hal, single, pair, saving, needs.Count);
        }

        public async Task<string?> AddAsync(string userId, int ingredientId, string? market, decimal price, double amount, string? unit)
        {
            var ingredient = await _context.Ingredients.FindAsync(ingredientId);
            if (ingredient == null || !Baskets.Markets.Contains(market)) return "Malzemeyi ve marketi listeden seç.";
            if (price is <= 0 or > 100_000) return "Fiyatı lira olarak gir.";

            var byWeight = unit == "tarti";
            var text = byWeight ? "kg" : $"{amount.ToString("0.##", CultureInfo.GetCultureInfo("tr-TR"))} {unit}";
            var grams = byWeight ? 1000
                : unit == "adet" && ingredient.PieceGrams > 0 ? amount * ingredient.PieceGrams.Value
                : unit is "g" or "kg" or "ml" or "l" or "adet" or "demet" ? UnitConverter.ToGrams(amount, unit, ingredient.CatalogHead()) ?? 0 : 0;
            if (grams is < 1 or > 50_000) return "Paket miktarını kontrol et.";

            // Yanlış yazılan fiyat bütün karşılaştırmayı bozar: bilinenden 6 kat sapan giriş kabul edilmez.
            var perKg = (double)price / grams * 1000;
            var known = (await GetOffersAsync(new[] { ingredientId })).Where(o => o.Market != market).Select(o => (double)o.PerKg).Order().ToList();
            var reference = known.Count >= 2 ? known[known.Count / 2] : 0;
            if (reference > 0 && (perKg > reference * 6 || perKg < reference / 6))
                return "Bu fiyat diğer marketlerden çok farklı. Fiyatı ve paket miktarını kontrol et.";

            var row = await _context.MarketPrices.FirstOrDefaultAsync(p => p.UserId == userId && p.IngredientId == ingredientId && p.Market == market);
            if (row == null) _context.MarketPrices.Add(row = new MarketPrice { UserId = userId, IngredientId = ingredientId, Market = market! });
            (row.Price, row.PackGrams, row.PackText, row.ByWeight, row.SeenAt) = (Math.Round(price, 2), grams, text, byWeight, DateTime.UtcNow);
            await _context.SaveChangesAsync();
            return null;
        }

        public Task RemoveAsync(string userId, int id) =>
            _context.MarketPrices.Where(p => p.Id == id && p.UserId == userId).ExecuteDeleteAsync();

        public Task<List<MarketPrice>> HistoryAsync(int ingredientId)
        {
            var since = DateTime.UtcNow.AddDays(-FreshDays);
            return _context.MarketPrices.AsNoTracking().Include(p => p.Ingredient)
                .Where(p => p.IngredientId == ingredientId && p.SeenAt >= since).OrderByDescending(p => p.SeenAt).ToListAsync();
        }

        /// Marketlerin genel ucuzluğu: en az iki markette fiyatı olan ürünlerde o marketin en ucuza göre ortalama farkı.
        public static List<MarketRank> Rank(IEnumerable<Offer> offers)
        {
            var list = offers.ToList();
            var ratios = list.GroupBy(o => o.IngredientId).Where(g => g.Select(o => o.Market).Distinct().Count() > 1)
                .SelectMany(g => { var min = g.Min(o => o.PerKg); return g.Select(o => (o.Market, Ratio: (double)(o.PerKg / min), Best: o.PerKg == min)); })
                .ToLookup(x => x.Market);
            return list.GroupBy(o => o.Market).Select(g => new MarketRank(g.Key, g.Count(), ratios[g.Key].Count(), ratios[g.Key].Count(x => x.Best),
                    ratios[g.Key].Any() ? ratios[g.Key].Average(x => x.Ratio) - 1 : null))
                .OrderBy(m => m.Extra ?? double.MaxValue).ThenByDescending(m => m.Items).ToList();
        }

        public async Task<Dictionary<int, double>> PerKgAsync(IReadOnlyCollection<Ingredient> ingredients)
        {
            var offers = (await GetOffersAsync(ingredients.Select(i => i.Id).ToList())).GroupBy(o => o.IngredientId)
                .ToDictionary(g => g.Key, g => (double)g.Min(o => o.PerKg));
            var hal = await _hal.GetAsync();

            foreach (var i in ingredients.Where(i => !offers.ContainsKey(i.Id)))
                if (i.CatalogHead() is { } head && hal.PerKg.TryGetValue(head.Name, out var price)) offers[i.Id] = price;
            return offers;
        }
    }
}
