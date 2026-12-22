using AkilliYemekTarifOneriSistemi.Models;

namespace AkilliYemekTarifOneriSistemi.Domain
{
    public sealed record SafetyResult(bool IsAllowed, string? Reason)
    {
        public static readonly SafetyResult Ok = new(true, null);
        public static SafetyResult Blocked(string reason) => new(false, reason);
    }

    public sealed record FoodRestrictions(
        string Diet,
        Allergen Allergens,
        IReadOnlySet<int> BlockedIngredientIds,
        IReadOnlySet<string> BlockedNames)
    {
        public static readonly FoodRestrictions None =
            new("normal", Allergen.None, new HashSet<int>(), new HashSet<string>());

        public bool HasAllergies => Allergens != Allergen.None || BlockedIngredientIds.Count > 0;
    }

    public static class DietRules
    {
        public const double KetoMaxNetCarbsPerServing = 15;

        public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
        {
            ["normal"] = "Normal",
            ["vejetaryen"] = "Vejetaryen",
            ["vegan"] = "Vegan",
            ["pesketaryen"] = "Pesketaryen",
            ["glutensiz"] = "Glutensiz",
            ["keto"] = "Ketojenik"
        };

        public static string Normalize(string? diet) => TurkishText.Fold(diet).Replace("-", "").Replace(" ", "") switch
        {
            "vegan" => "vegan",
            "vejetaryen" or "vejeteryan" or "vejeteryen" or "vegetarian" => "vejetaryen",
            "pesketaryen" or "pesketeryan" or "pescatarian" => "pesketaryen",
            "glutensiz" or "glutenfree" => "glutensiz",
            "keto" or "ketojenik" or "ketogenic" => "keto",
            _ => "normal"
        };

        public static string Label(string? diet) => Labels[Normalize(diet)];

        public static SafetyResult Check(Recipe recipe, FoodRestrictions restrictions)
        {
            var diet = Normalize(restrictions.Diet);
            if (diet == "normal" && !restrictions.HasAllergies) return SafetyResult.Ok;

            var items = recipe.RecipeIngredients;
            if (items.Count == 0)
                return SafetyResult.Blocked("Malzeme listesi olmadığı için uygunluğu doğrulanamadı");

            foreach (var ri in items)
            {
                var result = CheckIngredient(ri.Ingredient, restrictions);
                if (!result.IsAllowed) return result;
            }

            if (diet == "keto")
            {
                var perServing = recipe.PerServing();
                if (perServing == null || !perServing.IsReliable)
                    return SafetyResult.Blocked("Karbonhidrat değeri bilinmiyor");
                if (Math.Max(0, perServing.Carbs - perServing.Fiber) > KetoMaxNetCarbsPerServing)
                    return SafetyResult.Blocked("Porsiyondaki net karbonhidrat keto için yüksek");
            }

            return SafetyResult.Ok;
        }

        public static SafetyResult CheckIngredient(Ingredient ingredient, FoodRestrictions restrictions)
        {
            var diet = Normalize(restrictions.Diet);

            if (restrictions.BlockedIngredientIds.Contains(ingredient.Id))
                return SafetyResult.Blocked($"{ingredient.Name} alerji listende");

            if (restrictions.BlockedNames.Count > 0)
            {
                var names = IngredientCatalog.ClassifyCached(ingredient.Name).Matches.Select(m => m.Name);
                if (names.Any(restrictions.BlockedNames.Contains))
                    return SafetyResult.Blocked($"{ingredient.Name} alerji listendeki bir malzemeyi içeriyor");
            }

            var overlap = ingredient.Allergens & restrictions.Allergens;
            if (overlap != Allergen.None)
                return SafetyResult.Blocked($"{ingredient.Name}: {string.Join(", ", FoodLabels.Describe(overlap))}");

            if (!ingredient.IsClassified && (restrictions.Allergens != Allergen.None || diet is not ("normal" or "keto")))
                return SafetyResult.Blocked($"{ingredient.Name} henüz sınıflandırılmadı");

            var blockedByDiet = diet switch
            {
                "vegan" => ingredient.Source > FoodSource.Plant,
                "vejetaryen" => ingredient.Source >= FoodSource.Gelatin,
                "pesketaryen" => ingredient.Source is FoodSource.Gelatin or FoodSource.Meat,
                "glutensiz" => ingredient.Allergens.HasFlag(Allergen.Gluten),
                _ => false
            };
            return blockedByDiet
                ? SafetyResult.Blocked($"{ingredient.Name} {Label(diet).ToLowerInvariant()} beslenmeye uygun değil")
                : SafetyResult.Ok;
        }

        public static string BestLabel(Recipe recipe)
        {
            foreach (var diet in new[] { "vegan", "vejetaryen", "pesketaryen" })
                if (Check(recipe, FoodRestrictions.None with { Diet = diet }).IsAllowed)
                    return diet;
            return "normal";
        }
    }
}
