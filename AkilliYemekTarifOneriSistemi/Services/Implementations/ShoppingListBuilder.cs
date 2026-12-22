using System.Globalization;
using System.Text;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public static class ShoppingListBuilder
    {
        private static readonly string[] AisleOrder =
        {
            "Sebze", "Meyve", "Et", "Balık", "Süt", "Kahvaltılık", "Bakliyat", "Fırın", "Kuruyemiş", "Temel", "Baharat", "Diğer"
        };

        public static List<ShoppingListItem> Build(WeeklyPlan plan)
        {
            var items = new Dictionary<int, ShoppingListItem>();
            var heads = new Dictionary<int, CatalogItem?>();

            foreach (var planItem in plan.Items)
            {
                var recipe = planItem.Recipe;
                if (recipe == null) continue;
                var factor = (double)planItem.Portions * Math.Max(1, plan.Persons) / Math.Max(1, recipe.Servings ?? 1);

                foreach (var ri in recipe.RecipeIngredients)
                {
                    if (TurkishText.Fold(ri.Ingredient.Name) == "su") continue;

                    if (!items.TryGetValue(ri.IngredientId, out var row))
                    {
                        heads[ri.IngredientId] = ri.Ingredient.CatalogHead();
                        items[ri.IngredientId] = row = new ShoppingListItem
                        {
                            IngredientId = ri.IngredientId,
                            IngredientName = ri.Ingredient.Name,
                            Aisle = ri.Ingredient.Aisle ?? "Diğer"
                        };
                    }

                    if (ri.CalculatedGrams > 0) row.TotalGrams += ri.CalculatedGrams * factor;
                    else if (ri.Amount > 0) row.Unmeasured = $"{(double)ri.Amount * factor:0.##} {ri.Unit}";

                    if (!row.UsedInRecipes.Contains(recipe.Title)) row.UsedInRecipes.Add(recipe.Title);
                }
            }

            foreach (var row in items.Values.Where(r => r.TotalGrams > 0))
                (row.DisplayAmount, row.DisplayUnit) = UnitConverter.ForShopping(row.TotalGrams, heads[row.IngredientId]);

            return items.Values
                .OrderBy(x => Array.IndexOf(AisleOrder, x.Aisle) is var i and >= 0 ? i : 99)
                .ThenBy(x => x.IngredientName, StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), true))
                .ToList();
        }

        public static byte[] ToCsv(IEnumerable<ShoppingListItem> items)
        {
            var csv = new StringBuilder("Reyon;Malzeme;Miktar;Tarifler\r\n");
            foreach (var i in items)
                csv.Append(string.Join(';', new[] { i.Aisle, i.IngredientName, i.DisplayText, string.Join(", ", i.UsedInRecipes) }.Select(Cell)))
                    .Append("\r\n");
            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        }

        private static string Cell(string value)
        {
            if (value.Length > 0 && "=+-@\t".Contains(value[0])) value = "'" + value;
            return value.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
        }
    }
}
