using AkilliYemekTarifOneriSistemi.Art;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;

namespace AkilliYemekTarifOneriSistemi.Services.Interfaces
{
    public interface INutritionService
    {
        Task<NutritionFacts?> RecalculateAsync(int recipeId);
    }

    public interface IFoodDataClient
    {
        Task<FoodData?> LookupAsync(string term, CancellationToken ct = default);
    }

    public sealed record FoodData(double Kcal, double Protein, double Fat, double Carbs, double Fiber, double Sugar);

    public interface IHealthProfileService
    {
        Task<UserProfile?> GetProfileAsync(string userId);
        Task<UserProfile> GetOrCreateProfileAsync(string userId);
        HealthSummary Summarize(UserProfile profile);
    }

    public sealed record HealthSummary(
        double Bmi, string BmiCategory, double Maintenance, double Target, MacroTarget Macros, string? Note);

    public interface IUserFoodService
    {
        Task<List<UserAllergy>> GetAllergiesAsync(string userId);
        Task<List<UserDislike>> GetDislikesAsync(string userId);
        Task AddAllergyAsync(string userId, int ingredientId);
        Task RemoveAllergyAsync(string userId, int ingredientId);
        Task AddDislikeAsync(string userId, int ingredientId);
        Task RemoveDislikeAsync(string userId, int ingredientId);
        Task SetAllergenGroupsAsync(string userId, Allergen groups);
        Task<FoodRestrictions> GetRestrictionsAsync(string userId, string? dietOverride = null);
        Task<UserTaste> GetTasteAsync(string userId);
        Task<bool> SetFavoriteAsync(string userId, int recipeId, bool favorite);
        Task<bool> RateAsync(string userId, int recipeId, int score);
    }

    public sealed class RecommendationQuery
    {
        public List<int> IngredientIds { get; set; } = new();
        public List<int> ExcludeIds { get; set; } = new();
        public int? MaxMinutes { get; set; }
        public double? ServingCalories { get; set; }
        public string? Diet { get; set; }
        public string? Meal { get; set; }
        public int Top { get; set; } = 12;
    }

    public sealed record RecommendationSet(List<ScoredRecipe> Items, int ExcludedForSafety, int TotalRecipes);

    public interface IRecommendationService
    {
        Task<RecommendationSet> RecommendAsync(string? userId, RecommendationQuery query);
    }

    public interface IWeeklyPlanService
    {
        Task<PlanPreview?> PreviewAsync(string userId, DateTime start, int seed, int? persons = null, bool withSnack = false);
        Task<int?> SaveAsync(string userId, DateTime start, int seed, int? persons = null, bool withSnack = false);
        Task<WeeklyPlan?> GetAsync(string userId, int planId);
        Task<bool> SwapMealAsync(string userId, int itemId);
    }

    public sealed record PlanPreview(DateTime Start, int Seed, int Persons, bool WithSnack, HealthSummary Health, List<PlanDay> Days);

    public sealed record PlanDay(DateTime Date, List<PlanMeal> Meals)
    {
        public double Calories => Meals.Sum(m => m.Calories ?? 0);
    }

    public sealed record PlanMeal(
        int ItemId, string Meal, int RecipeId, string Title, DishVisual Visual, int Minutes, double Portions, double? Calories);

    public interface ISupportChatService
    {
        Task<List<SupportMessage>> GetMessagesAsync(string userId, bool readByAdmin, DateTime? afterUtc = null);
        Task SendAsync(string userId, string? userEmail, string senderRole, string message);
        Task<List<SupportThread>> GetThreadsAsync(int take = 100);
    }
}
