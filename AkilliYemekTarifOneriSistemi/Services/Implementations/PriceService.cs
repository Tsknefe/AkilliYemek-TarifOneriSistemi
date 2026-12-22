using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public class PriceService : IPriceService
    {
        public const int FreshDays = 14;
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
            return await _context.MarketPrices.AsNoTracking()
                .Where(p => ingredientIds.Contains(p.IngredientId) && p.UserId == MarketPriceFeed.Owner && p.SeenAt >= since)
                .Select(p => new Offer(p.IngredientId, p.Market, p.Price, p.PackGrams, p.ByWeight, p.SeenAt)).ToListAsync();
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

        public Task<List<MarketPrice>> ForItemAsync(int ingredientId)
        {
            var since = DateTime.UtcNow.AddDays(-FreshDays);
            return _context.MarketPrices.AsNoTracking()
                .Where(p => p.IngredientId == ingredientId && p.UserId == MarketPriceFeed.Owner && p.SeenAt >= since).ToListAsync();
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
