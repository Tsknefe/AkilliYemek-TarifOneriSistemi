using AkilliYemekTarifOneriSistemi.Models;

namespace AkilliYemekTarifOneriSistemi.Domain
{
    public sealed record MacroTarget(double Protein, double Fat, double Carbs);

    public sealed class ScoringRequest
    {
        public IReadOnlySet<int> AvailableIngredientIds { get; init; } = new HashSet<int>();
        public int? MaxMinutes { get; init; }
        public double? ServingCalories { get; init; }
        public MacroTarget? ServingMacros { get; init; }
        public UserTaste? Taste { get; init; }
        public IReadOnlyDictionary<int, int> DaysSinceEaten { get; init; } = new Dictionary<int, int>();
    }

    public sealed class UserTaste
    {
        public IReadOnlySet<int> FavoriteRecipeIds { get; init; } = new HashSet<int>();
        public IReadOnlySet<int> DislikedIngredientIds { get; init; } = new HashSet<int>();
        public IReadOnlyDictionary<int, int> Ratings { get; init; } = new Dictionary<int, int>();
        public IReadOnlyDictionary<int, double> IngredientAffinity { get; init; } = new Dictionary<int, double>();

        public bool HasSignal => FavoriteRecipeIds.Count > 0 || Ratings.Count > 0 || DislikedIngredientIds.Count > 0;

        public static Dictionary<int, double> BuildAffinity(IEnumerable<(Recipe Recipe, double Weight)> liked)
        {
            var result = new Dictionary<int, double>();
            foreach (var (recipe, weight) in liked)
                foreach (var ri in recipe.RecipeIngredients.Where(x => !RecipeScorer.IsPantry(x)))
                    result[ri.IngredientId] = result.GetValueOrDefault(ri.IngredientId) + weight;

            var max = result.Count == 0 ? 0 : result.Values.Max(Math.Abs);
            return max <= 0 ? result : result.ToDictionary(x => x.Key, x => x.Value / max);
        }
    }

    public sealed class ScoredRecipe
    {
        public required Recipe Recipe { get; init; }
        public double Score { get; init; }
        public double? IngredientMatch { get; init; }
        public double? TimeFit { get; init; }
        public double? CalorieFit { get; init; }
        public double? MacroFit { get; init; }
        public double? TasteFit { get; init; }
        public IReadOnlyList<string> Missing { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> Reasons { get; init; } = Array.Empty<string>();
        public int Percent => (int)Math.Round(Score * 100);
    }

    public static class RecipeScorer
    {
        private const double IngredientWeight = 0.40;
        private const double CalorieWeight = 0.20;
        private const double MacroWeight = 0.15;
        private const double TasteWeight = 0.15;
        private const double TimeWeight = 0.10;

        public static bool IsPantry(RecipeIngredient ri) => ri.Ingredient?.CatalogHead()?.IsPantry == true;

        public static ScoredRecipe? Score(Recipe recipe, ScoringRequest request)
        {
            var parts = new List<(double Value, double Weight)>();
            var reasons = new List<string>();
            var missing = new List<string>();

            double? ingredientMatch = null;
            if (request.AvailableIngredientIds.Count > 0)
            {
                var needed = recipe.RecipeIngredients.Where(ri => !IsPantry(ri)).ToList();
                if (needed.Count == 0) return null;

                var have = needed.Count(ri => request.AvailableIngredientIds.Contains(ri.IngredientId));
                if (have == 0) return null;

                missing.AddRange(needed.Where(ri => !request.AvailableIngredientIds.Contains(ri.IngredientId))
                    .Select(ri => ri.Ingredient.Name));

                ingredientMatch = (double)have / needed.Count;
                parts.Add((ingredientMatch.Value, IngredientWeight));
                reasons.Add(missing.Count == 0 ? "Tüm malzemeler elinde" : $"{needed.Count} malzemenin {have} tanesi elinde");
            }

            double? timeFit = null;
            if (request.MaxMinutes is > 0)
            {
                var over = recipe.TotalMinutes - request.MaxMinutes.Value;
                if (over > request.MaxMinutes.Value * 0.5) return null;
                timeFit = over <= 0 ? 1 : 1 - (double)over / (request.MaxMinutes.Value * 0.5);
                parts.Add((timeFit.Value, TimeWeight));
                reasons.Add(over <= 0 ? $"{recipe.TotalMinutes} dakikada hazır" : $"Süreni {over} dakika aşıyor");
            }

            var serving = recipe.PerServing();
            double? calorieFit = null;
            if (request.ServingCalories is > 0)
            {
                calorieFit = serving == null ? 0.35 : Closeness(serving.Calories, request.ServingCalories.Value, 0.35);
                if (serving is { IsReliable: false }) calorieFit *= 0.8;
                parts.Add((calorieFit.Value, CalorieWeight));
                if (serving != null && calorieFit >= 0.8) reasons.Add($"Porsiyonu {serving.Calories:0} kcal, hedefine yakın");
            }

            double? macroFit = null;
            if (request.ServingMacros is { } m)
            {
                macroFit = serving == null
                    ? 0.35
                    : (Closeness(serving.Protein, m.Protein, 0.6) + Closeness(serving.Fat, m.Fat, 0.6) + Closeness(serving.Carbs, m.Carbs, 0.6)) / 3;
                parts.Add((macroFit.Value, MacroWeight));
                if (serving != null && serving.Protein >= m.Protein * 0.9 && macroFit >= 0.6) reasons.Add($"Porsiyonda {serving.Protein:0} g protein");
            }

            double? tasteFit = null;
            if (request.Taste is { HasSignal: true } taste)
            {
                tasteFit = Taste(recipe, taste, reasons);
                parts.Add((tasteFit.Value, TasteWeight));
            }

            var weight = parts.Sum(p => p.Weight);
            var score = weight > 0 ? parts.Sum(p => p.Value * p.Weight) / weight : 0.5;

            if (request.DaysSinceEaten.TryGetValue(recipe.Id, out var days) && days < 14)
                score *= 0.75 + 0.25 * Math.Max(0, days) / 14.0;

            return new ScoredRecipe
            {
                Recipe = recipe,
                Score = Math.Clamp(score, 0, 1),
                IngredientMatch = ingredientMatch,
                TimeFit = timeFit,
                CalorieFit = calorieFit,
                MacroFit = macroFit,
                TasteFit = tasteFit,
                Missing = missing,
                Reasons = reasons
            };
        }

        public static double Closeness(double value, double target, double tolerance)
        {
            if (target <= 0) return 0;
            var x = (value - target) / target / tolerance;
            return Math.Exp(-0.5 * x * x);
        }

        private static double Taste(Recipe recipe, UserTaste taste, List<string> reasons)
        {
            var value = 0.5;
            var main = recipe.RecipeIngredients.Where(ri => !IsPantry(ri)).ToList();

            if (main.Count > 0 && taste.IngredientAffinity.Count > 0)
                value += 0.35 * main.Average(ri => taste.IngredientAffinity.GetValueOrDefault(ri.IngredientId));

            if (taste.Ratings.TryGetValue(recipe.Id, out var rating))
            {
                value += (rating - 3) * 0.2;
                if (rating >= 4) reasons.Add($"Bu tarife {rating} yıldız vermiştin");
            }
            if (taste.FavoriteRecipeIds.Contains(recipe.Id))
            {
                value += 0.3;
                reasons.Add("Favorilerinde");
            }

            var disliked = main.Where(ri => taste.DislikedIngredientIds.Contains(ri.IngredientId)).ToList();
            if (disliked.Count > 0)
            {
                value -= 0.6;
                reasons.Add($"Sevmediğin {disliked[0].Ingredient.Name.ToLower(new System.Globalization.CultureInfo("tr-TR"))} var");
            }
            return Math.Clamp(value, 0, 1);
        }

        public static List<ScoredRecipe> Diversify(IEnumerable<ScoredRecipe> scored, int top, double relevance = 0.8)
        {
            var pool = scored.OrderByDescending(x => x.Score).ThenBy(x => x.Recipe.Id).Take(Math.Max(top * 4, 40)).ToList();
            var chosen = new List<ScoredRecipe>();

            while (chosen.Count < top && pool.Count > 0)
            {
                var best = pool.MaxBy(c => relevance * c.Score
                    - (1 - relevance) * (chosen.Count == 0 ? 0 : chosen.Max(s => Similarity(c.Recipe, s.Recipe))))!;
                chosen.Add(best);
                pool.Remove(best);
            }
            return chosen;
        }

        public static double Similarity(Recipe a, Recipe b)
        {
            var x = a.RecipeIngredients.Where(i => !IsPantry(i)).Select(i => i.IngredientId).ToHashSet();
            var y = b.RecipeIngredients.Where(i => !IsPantry(i)).Select(i => i.IngredientId).ToHashSet();
            var union = x.Union(y).Count();
            return union == 0 ? 0 : (double)x.Intersect(y).Count() / union;
        }
    }
}
