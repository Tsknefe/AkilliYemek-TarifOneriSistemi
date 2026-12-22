using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public class RecommendationService : IRecommendationService
    {
        private readonly IRecipeService _recipes;
        private readonly IUserFoodService _food;
        private readonly IHealthProfileService _health;

        public RecommendationService(IRecipeService recipes, IUserFoodService food, IHealthProfileService health)
        {
            _recipes = recipes;
            _food = food;
            _health = health;
        }

        public async Task<RecommendationSet> RecommendAsync(string? userId, RecommendationQuery query)
        {
            var restrictions = FoodRestrictions.None with { Diet = DietRules.Normalize(query.Diet) };
            UserTaste? taste = null;
            double? calories = query.ServingCalories;
            MacroTarget? macros = null;
            var meal = Meals.FromTag(query.Meal);

            if (userId != null)
            {
                restrictions = await _food.GetRestrictionsAsync(userId, query.Diet);
                taste = await _food.GetTasteAsync(userId);

                var profile = await _health.GetProfileAsync(userId);
                if (profile != null)
                {
                    var health = _health.Summarize(profile);
                    var share = Meals.Share(meal ?? "");
                    calories ??= health.Target * share;
                    var scale = calories.Value / health.Target;
                    macros = new MacroTarget(health.Macros.Protein * scale, health.Macros.Fat * scale, health.Macros.Carbs * scale);
                }
            }

            var all = await _recipes.GetAllAsync();
            var names = all.SelectMany(r => r.RecipeIngredients).Where(ri => query.IngredientIds.Contains(ri.IngredientId))
                .Select(ri => ri.Ingredient.CatalogHead()?.Name).OfType<string>().Distinct().ToList();

            var request = new ScoringRequest
            {
                AvailableNames = names,
                AvailableIngredientIds = query.IngredientIds.ToHashSet(),
                MaxMinutes = query.MaxMinutes,
                ServingCalories = calories,
                ServingMacros = macros,
                Taste = taste
            };

            var excluded = 0;
            var scored = new List<ScoredRecipe>();
            foreach (var recipe in all)
            {
                if (meal != null && !recipe.HasMealTag(Meals.Tag(meal))) continue;
                if (query.ExcludeIds.Count > 0 && recipe.RecipeIngredients.Any(ri => query.ExcludeIds.Contains(ri.IngredientId))) continue;
                if (!DietRules.Check(recipe, restrictions).IsAllowed) { excluded++; continue; }
                if (RecipeScorer.Score(recipe, request) is { } s) scored.Add(s);
            }

            var top = Math.Clamp(query.Top, 1, 50);
            return new RecommendationSet(RecipeScorer.Diversify(scored, top), excluded, all.Count);
        }
    }
}
