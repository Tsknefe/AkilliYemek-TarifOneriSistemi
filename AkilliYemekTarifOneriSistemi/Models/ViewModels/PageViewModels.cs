using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;

namespace AkilliYemekTarifOneriSistemi.Models.ViewModels
{
    public class RecommendationPageViewModel
    {
        public List<Ingredient> Ingredients { get; set; } = new();
        public HashSet<int> Selected { get; set; } = new();
        public HashSet<int> Excluded { get; set; } = new();
        public int? Minutes { get; set; }
        public string? Meal { get; set; }
        public string? Diet { get; set; }
        public double? Kcal { get; set; }
        public bool AiEnabled { get; set; }
        public bool HasQuery { get; set; }
        public RecommendationSet? Result { get; set; }
    }

    public class RecipeListViewModel
    {
        public List<Recipe> Recipes { get; set; } = new();
        public string? Query { get; set; }
        public string? Meal { get; set; }
        public string? Diet { get; set; }
        public int? Minutes { get; set; }
    }

    public class RecipeDetailsViewModel
    {
        public Recipe Recipe { get; set; } = null!;
        public bool IsFavorite { get; set; }
        public int? MyRating { get; set; }
        public double? AverageRating { get; set; }
        public int RatingCount { get; set; }
        public SafetyResult Safety { get; set; } = SafetyResult.Ok;
        public Allergen Allergens { get; set; }
        public bool AllergensComplete { get; set; }
    }

    public class FoodPreferencesViewModel
    {
        public Allergen Groups { get; set; }
        public List<UserAllergy> Allergies { get; set; } = new();
        public List<UserDislike> Dislikes { get; set; } = new();
        public List<Ingredient> Ingredients { get; set; } = new();
    }

    public class ProfileSummaryViewModel
    {
        public UserProfile Profile { get; set; } = null!;
        public HealthSummary Health { get; set; } = null!;
        public List<string> Avoiding { get; set; } = new();
    }
}
