using System.ComponentModel.DataAnnotations;
using AkilliYemekTarifOneriSistemi.Domain;

namespace AkilliYemekTarifOneriSistemi.Models
{
    public class Ingredient
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Malzeme adı zorunludur")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(100)]
        public string? EnglishName { get; set; }

        [StringLength(30)]
        public string? DefaultUnit { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [StringLength(30)]
        public string? Aisle { get; set; }

        public FoodSource Source { get; set; }
        public Allergen Allergens { get; set; }
        public bool IsClassified { get; set; }
        public bool IsReviewed { get; set; }

        [Range(0, 1000)] public double? Kcal { get; set; }
        [Range(0, 100)] public double? Protein { get; set; }
        [Range(0, 100)] public double? Fat { get; set; }
        [Range(0, 100)] public double? Carbs { get; set; }
        [Range(0, 100)] public double? Fiber { get; set; }
        [Range(0, 100)] public double? Sugar { get; set; }
        [Range(0, 5000)] public double? PieceGrams { get; set; }

        public ICollection<RecipeIngredient> RecipeIngredients { get; set; } = new List<RecipeIngredient>();

        public void ApplyCatalog()
        {
            if (IsReviewed) return;

            var c = IngredientCatalog.Classify(Name);
            Source = c.Source;
            Allergens = c.Allergens;
            IsClassified = c.IsCertain;

            var head = c.Head;
            if (head == null) return;

            EnglishName ??= head.English;
            Aisle = head.Aisle;
            Kcal ??= head.Kcal;
            Protein ??= head.Protein;
            Fat ??= head.Fat;
            Carbs ??= head.Carbs;
            Fiber ??= head.Fiber;
            Sugar ??= head.Sugar;
            PieceGrams ??= head.PieceGrams;
        }

        public CatalogItem? CatalogHead() => IngredientCatalog.ClassifyCached(Name).Head;
    }
}
