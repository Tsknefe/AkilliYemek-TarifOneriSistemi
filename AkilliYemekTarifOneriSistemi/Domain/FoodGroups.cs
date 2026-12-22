using AkilliYemekTarifOneriSistemi.Models;

namespace AkilliYemekTarifOneriSistemi.Domain
{
    public enum ProteinGroup { Other, RedMeat, ProcessedMeat, Poultry, Fish, Legume, Egg }

    /// Planın haftalık dengesi: balık en az 2, kurubaklagil 2-3 öğün, günde en az 25 g lif (TÜBER).
    public sealed record PlanBalance(int Fish, int Legume, int RedMeat, int Processed, double Fiber, double Protein)
    {
        public const int FishTarget = 2;
        public const int LegumeTarget = 3;
        public const double FiberTarget = 25;
    }

    public static class FoodGroups
    {
        // Biri evde yoksa öteki çoğu tarifte yerini tutar.
        private static readonly string[][] Swaps =
        {
            new[] { "Biber", "Kapya biber", "Dolmalık biber" },
            new[] { "Domates", "Cherry domates" },
            new[] { "Soğan", "Taze soğan", "Pırasa" },
            new[] { "Ispanak", "Pazı", "Semizotu" },
            new[] { "Kaşar peyniri", "Mozzarella", "Tulum peyniri", "Parmesan" },
            new[] { "Beyaz peynir", "Lor peyniri" },
            new[] { "Tavuk göğsü", "Tavuk but", "Tavuk", "Hindi eti" },
            new[] { "Dana eti", "Kuzu eti" },
            new[] { "Nohut", "Haşlanmış nohut" },
            new[] { "Makarna", "Erişte" },
            new[] { "Bulgur", "Kinoa", "Pirinç" },
            new[] { "Ceviz", "Fındık", "Badem" },
            new[] { "Elma", "Armut" }
        };

        public static bool CanReplace(string? wanted, string? have) =>
            wanted != null && have != null && wanted != have && Swaps.Any(s => s.Contains(wanted) && s.Contains(have));

        public static ProteinGroup Of(CatalogItem? item) => item switch
        {
            null => ProteinGroup.Other,
            { Name: "Sucuk" or "Pastırma" or "Sosis" or "Salam" or "Jambon" } => ProteinGroup.ProcessedMeat,
            { Name: "Tavuk göğsü" or "Tavuk but" or "Tavuk" or "Hindi eti" } => ProteinGroup.Poultry,
            { Aisle: "Et" } => ProteinGroup.RedMeat,
            { Aisle: "Balık" } => ProteinGroup.Fish,
            { Name: "Mercimek" or "Nohut" or "Haşlanmış nohut" or "Kuru fasulye" or "Barbunya" or "Börülce" or "Tofu" } => ProteinGroup.Legume,
            { Name: "Yumurta" } => ProteinGroup.Egg,
            _ => ProteinGroup.Other
        };

        /// Proteinin çoğunu veren grup. Payı beşte birin altındaysa yemek o gruptan sayılmaz.
        public static ProteinGroup Of(Recipe recipe)
        {
            var parts = recipe.RecipeIngredients.Select(ri =>
            {
                var head = ri.Ingredient.CatalogHead();
                return (Group: Of(head), Protein: ri.EdibleGrams * (ri.Ingredient.Protein ?? head?.Protein ?? 0));
            }).ToList();

            var total = parts.Sum(p => p.Protein);
            var main = parts.Where(p => p.Group != ProteinGroup.Other).GroupBy(p => p.Group)
                .Select(g => (g.Key, Sum: g.Sum(p => p.Protein))).OrderByDescending(g => g.Sum).FirstOrDefault();
            return total > 0 && main.Sum >= total * 0.2 ? main.Key : ProteinGroup.Other;
        }
    }
}
