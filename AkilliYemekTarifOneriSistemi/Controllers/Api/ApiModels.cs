using System.ComponentModel.DataAnnotations;
using AkilliYemekTarifOneriSistemi.Art;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;

namespace AkilliYemekTarifOneriSistemi.Controllers.Api
{
    public sealed record IngredientDto(int Id, string Name, string Aisle);

    public sealed record NutritionDto(int Calories, double Protein, double Fat, double Carbs, double Fiber, double Sugar, bool Reliable);

    public sealed record RecipeCardDto(
        int Id, string Title, string? Description, string? ImageUrl, int Minutes, int Servings, string Diet, List<string> Meals, int? Calories);

    public sealed record RecipeIngredientDto(int IngredientId, string Name, double Amount, string Unit, List<string> Allergens);

    public sealed record RecipeDetailDto(
        RecipeCardDto Recipe, string? Difficulty, string? Category, List<RecipeIngredientDto> Ingredients, List<string> Steps, List<string> Tips,
        NutritionDto? PerServing, List<string> Allergens, bool AllergensComplete, bool IsFavorite, int? MyRating, double? AverageRating, string? Warning);

    public sealed record RecommendationDto(RecipeCardDto Recipe, int Percent, List<string> Reasons, List<string> Missing);

    public sealed record RecommendationResponse(List<RecommendationDto> Items, int ExcludedForSafety);

    public sealed class RecommendationRequest
    {
        public List<int>? IngredientIds { get; set; }
        public List<int>? ExcludeIds { get; set; }
        [Range(1, 600)] public int? MaxMinutes { get; set; }
        [Range(50, 3000)] public double? CaloriesPerServing { get; set; }
        public string? Diet { get; set; }
        public string? Meal { get; set; }
        [Range(1, 50)] public int Top { get; set; } = 12;
    }

    public sealed class AssistantRequest
    {
        [Required, StringLength(500)] public string Text { get; set; } = "";
    }

    public sealed class RatingRequest
    {
        [Range(1, 5)] public int Score { get; set; }
    }

    public sealed class ProfileDto
    {
        [Range(13, 120)] public int Age { get; set; }
        [Range(100, 250)] public double HeightCm { get; set; }
        [Range(25, 400)] public double WeightKg { get; set; }
        [Required] public string Gender { get; set; } = "Male";
        [Required] public string ActivityLevel { get; set; } = "sedentary";
        [Required] public string Goal { get; set; } = "Maintain";
        [Required] public string Diet { get; set; } = "normal";
        [Range(1, 12)] public int HouseholdSize { get; set; } = 1;
        public List<string> AllergenGroups { get; set; } = new();
    }

    public sealed record ProfileResponse(
        ProfileDto Profile, double Bmi, string BmiCategory, int Maintenance, int Target, string? Note,
        List<IngredientDto> Allergies, List<IngredientDto> Dislikes);

    public sealed record OptionDto(string Value, string Label);

    public sealed class PlanRequest
    {
        public DateTime? StartDate { get; set; }
        [Range(1, 12)] public int? Persons { get; set; }
        public bool WithSnack { get; set; }
    }

    public sealed record PlanSummaryDto(int Id, string Title, DateTime StartDate, int Persons);

    public sealed record PlanMealDto(int ItemId, string Meal, int RecipeId, string Title, string? ImageUrl, int Minutes, double Portions, int? Calories);

    public sealed record PlanDayDto(DateTime Date, int Calories, List<PlanMealDto> Meals);

    public sealed record PlanDto(int Id, string Title, DateTime StartDate, int Persons, int TargetCalories, List<PlanDayDto> Days);

    public sealed record ShoppingItemDto(int IngredientId, string Name, string Aisle, string Amount, List<string> Recipes, string? BestPrice, List<OfferDto> Offers,
        double PackAmount, string PackUnit);

    public sealed record OfferDto(string Market, double Cost, double PerKg, DateTime SeenAt);

    public sealed class PriceRequest
    {
        public int IngredientId { get; set; }
        [Required] public string Market { get; set; } = "";
        [Range(0.01, 100_000)] public decimal Price { get; set; }
        [Range(0, 50_000)] public double Amount { get; set; }
        [Required] public string Unit { get; set; } = "tarti";
    }

    public static class ApiMap
    {
        public static RecipeCardDto Card(Recipe r) => new(
            r.Id, r.Title, r.Description, RecipeVisual.Url(r), r.TotalMinutes, r.Servings ?? 1, DietRules.Label(DietRules.BestLabel(r)),
            Meals.All.Where(m => r.HasMealTag(Meals.Tag(m))).ToList(),
            r.PerServing() is { } n ? (int)Math.Round(n.Calories) : null);

        public static NutritionDto? Nutrition(Recipe r) => r.PerServing() is { } n
            ? new((int)Math.Round(n.Calories), Math.Round(n.Protein, 1), Math.Round(n.Fat, 1), Math.Round(n.Carbs, 1),
                Math.Round(n.Fiber, 1), Math.Round(n.Sugar, 1), n.IsReliable)
            : null;

        public static IngredientDto Ingredient(Ingredient i) => new(i.Id, i.Name, i.Aisle ?? "Diğer");

        public static PlanDto Plan(WeeklyPlan p) => new(
            p.Id, p.Title ?? "Haftalık plan", p.StartDate, p.Persons, (int)p.TargetCaloriesSnapshot,
            p.Items.GroupBy(i => p.DateOf(i.DayOfWeek)).OrderBy(g => g.Key).Select(g =>
            {
                var meals = g.OrderBy(i => Array.IndexOf(Meals.All, i.MealType)).Select(i => new PlanMealDto(
                    i.Id, i.MealType, i.RecipeId, i.Recipe.Title, RecipeVisual.Url(i.Recipe), i.Recipe.TotalMinutes, (double)i.Portions,
                    i.Recipe.PerServing() is { } n ? (int)Math.Round(n.Calories * (double)i.Portions) : null)).ToList();
                return new PlanDayDto(g.Key, meals.Sum(m => m.Calories ?? 0), meals);
            }).ToList());
    }
}
