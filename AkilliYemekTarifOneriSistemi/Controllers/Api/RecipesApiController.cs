using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Services.Ai;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Controllers.Api
{
    [Route("api/v1")]
    public class RecipesApiController : ApiBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IRecipeService _recipes;
        private readonly IIngredientService _ingredients;
        private readonly IRecommendationService _recommendations;
        private readonly IUserFoodService _food;
        private readonly IKitchenAssistant _assistant;

        public RecipesApiController(
            ApplicationDbContext context, IRecipeService recipes, IIngredientService ingredients,
            IRecommendationService recommendations, IUserFoodService food, IKitchenAssistant assistant)
        {
            _context = context;
            _recipes = recipes;
            _ingredients = ingredients;
            _recommendations = recommendations;
            _food = food;
            _assistant = assistant;
        }

        [HttpGet("ingredients")]
        public async Task<List<IngredientDto>> Ingredients(string? q) =>
            (await _ingredients.GetAllAsync(q)).Select(ApiMap.Ingredient).ToList();

        [HttpGet("recipes")]
        public async Task<List<RecipeCardDto>> Recipes(string? q, string? meal)
        {
            var tag = Meals.FromTag(meal) is { } m ? Meals.Tag(m) : null;
            return (await _recipes.GetAllAsync(q)).Where(r => tag == null || r.HasMealTag(tag)).Select(ApiMap.Card).ToList();
        }

        [HttpGet("recipes/favorites")]
        public async Task<List<RecipeCardDto>> Favorites()
        {
            var ids = await _context.FavoriteRecipes.Where(f => f.UserId == UserId)
                .OrderByDescending(f => f.CreatedAt).Select(f => f.RecipeId).ToListAsync();
            var byId = (await _recipes.GetAllAsync()).ToDictionary(r => r.Id);
            return ids.Where(byId.ContainsKey).Select(id => ApiMap.Card(byId[id])).ToList();
        }

        [HttpGet("recipes/{id:int}")]
        public async Task<ActionResult<RecipeDetailDto>> Recipe(int id)
        {
            var r = await _recipes.GetByIdAsync(id);
            if (r == null) return NotFound();

            var check = DietRules.Check(r, await _food.GetRestrictionsAsync(UserId));
            var ratings = await _context.RecipeRatings.Where(x => x.RecipeId == id).ToListAsync();
            var allergens = r.RecipeIngredients.Aggregate(Allergen.None, (a, ri) => a | ri.Ingredient.Allergens);

            return new RecipeDetailDto(
                ApiMap.Card(r), r.Difficulty, r.Category?.Name,
                r.RecipeIngredients.Select(ri => new RecipeIngredientDto(ri.IngredientId, ri.Ingredient.Name, (double)ri.Amount,
                    ri.Unit ?? "", FoodLabels.Describe(ri.Ingredient.Allergens).ToList())).ToList(),
                r.Steps().ToList(), r.Tips().ToList(), ApiMap.Nutrition(r),
                FoodLabels.Describe(allergens).ToList(),
                r.RecipeIngredients.Count > 0 && r.RecipeIngredients.All(ri => ri.Ingredient.IsClassified),
                await _context.FavoriteRecipes.AnyAsync(f => f.UserId == UserId && f.RecipeId == id),
                ratings.FirstOrDefault(x => x.UserId == UserId)?.Score,
                ratings.Count > 0 ? Math.Round(ratings.Average(x => x.Score), 1) : null,
                check.Reason);
        }

        [HttpPut("recipes/{id:int}/favorite")]
        public async Task<IActionResult> AddFavorite(int id) => await _food.SetFavoriteAsync(UserId, id, true) ? NoContent() : NotFound();

        [HttpDelete("recipes/{id:int}/favorite")]
        public async Task<IActionResult> RemoveFavorite(int id) => await _food.SetFavoriteAsync(UserId, id, false) ? NoContent() : NotFound();

        [HttpPut("recipes/{id:int}/rating")]
        public async Task<IActionResult> Rate(int id, RatingRequest body) =>
            await _food.RateAsync(UserId, id, body.Score) ? NoContent() : NotFound();

        [HttpGet("recipes/{id:int}/substitutes/{ingredientId:int}")]
        [EnableRateLimiting("ai")]
        public async Task<ActionResult<SubstituteResult>> Substitutes(int id, int ingredientId, CancellationToken ct) =>
            await _assistant.SubstitutesAsync(UserId, id, ingredientId, ct) is { } r ? r : NotFound();

        [HttpPost("recommendations")]
        public async Task<RecommendationResponse> Recommend(RecommendationRequest body)
        {
            var set = await _recommendations.RecommendAsync(UserId, new RecommendationQuery
            {
                IngredientIds = body.IngredientIds ?? new(),
                ExcludeIds = body.ExcludeIds ?? new(),
                MaxMinutes = body.MaxMinutes,
                ServingCalories = body.CaloriesPerServing,
                Diet = body.Diet,
                Meal = body.Meal,
                Top = body.Top
            });
            return new RecommendationResponse(set.Items.Select(s =>
                new RecommendationDto(ApiMap.Card(s.Recipe), s.Percent, s.Reasons.ToList(), s.Missing.ToList())).ToList(), set.ExcludedForSafety);
        }

        [HttpPost("assistant")]
        [EnableRateLimiting("ai")]
        public Task<AssistantResult> Assistant(AssistantRequest body, CancellationToken ct) => _assistant.UnderstandAsync(body.Text, ct);
    }
}
