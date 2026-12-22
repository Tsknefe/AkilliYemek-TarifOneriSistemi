namespace AkilliYemekTarifOneriSistemi.Domain
{
    /// Bir markette görülen fiyat. Tartıyla satılanda PackGrams 1000'dir ve gerektiği kadar alınır.
    public sealed record Offer(int IngredientId, string Market, decimal Price, double PackGrams, bool ByWeight, DateTime SeenAt)
    {
        public decimal PerKg => Price / (decimal)PackGrams * 1000;

        /// Kasada ödenecek tutar: paketli üründe tam paket sayılır.
        public (decimal Cost, int Packs) CostOf(double grams)
        {
            if (ByWeight) return (Math.Round(PerKg * (decimal)grams / 1000, 2), 0);
            var packs = Math.Max(1, (int)Math.Ceiling(grams / PackGrams - 0.03));
            return (packs * Price, packs);
        }
    }

    public sealed record Need(int IngredientId, double Grams);

    public sealed record BasketLine(int IngredientId, string Market, decimal Cost, int Packs);

    public sealed record Basket(IReadOnlyList<string> Markets, IReadOnlyList<BasketLine> Lines, int Missing)
    {
        public decimal Total => Lines.Sum(l => l.Cost);
    }

    public static class Baskets
    {
        public static readonly string[] Markets =
            { "A101", "BİM", "CarrefourSA", "Hakmar", "Migros", "ŞOK", "Tarım Kredi", "Pazar", "Kasap", "Manav", "Diğer" };

        /// En çok malzemesi bulunan, eşitlikte en ucuz olan market kümesi.
        public static Basket? Best(IReadOnlyCollection<Need> needs, IReadOnlyCollection<Offer> offers, int maxMarkets)
        {
            var ids = needs.Select(n => n.IngredientId).ToHashSet();
            var names = offers.Where(o => ids.Contains(o.IngredientId)).Select(o => o.Market).Distinct().Order().ToList();
            Basket? best = null;

            foreach (var set in Subsets(names, maxMarkets))
            {
                var basket = Fill(needs, offers, set);
                if (best == null || basket.Missing < best.Missing
                    || (basket.Missing == best.Missing && basket.Total < best.Total)) best = basket;
            }
            return best;
        }

        public static Basket Fill(IReadOnlyCollection<Need> needs, IReadOnlyCollection<Offer> offers, IReadOnlyList<string> markets)
        {
            var lines = new List<BasketLine>();
            foreach (var need in needs)
            {
                var line = offers.Where(o => o.IngredientId == need.IngredientId && markets.Contains(o.Market))
                    .Select(o => (o.Market, Pay: o.CostOf(need.Grams)))
                    .OrderBy(x => x.Pay.Cost).ThenBy(x => x.Market)
                    .Select(x => new BasketLine(need.IngredientId, x.Market, x.Pay.Cost, x.Pay.Packs))
                    .FirstOrDefault();
                if (line != null) lines.Add(line);
            }
            return new Basket(lines.Select(l => l.Market).Distinct().Order().ToList(), lines, needs.Count - lines.Count);
        }

        private static IEnumerable<IReadOnlyList<string>> Subsets(List<string> names, int max)
        {
            for (var i = 0; i < names.Count; i++)
            {
                yield return new[] { names[i] };
                if (max < 2) continue;
                for (var j = i + 1; j < names.Count; j++) yield return new[] { names[i], names[j] };
            }
        }
    }
}
