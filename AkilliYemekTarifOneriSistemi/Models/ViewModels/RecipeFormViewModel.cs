using System.ComponentModel.DataAnnotations;

namespace AkilliYemekTarifOneriSistemi.Models.ViewModels
{
    public class RecipeFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tarif adı zorunlu"), StringLength(100, ErrorMessage = "En fazla 100 karakter")]
        public string Title { get; set; } = "";

        [StringLength(500, ErrorMessage = "En fazla 500 karakter")]
        public string? Description { get; set; }

        [Range(1, 300, ErrorMessage = "1-300 dakika arasında olmalı")]
        public int CookingTime { get; set; } = 30;

        [Range(0, 600, ErrorMessage = "0-600 dakika arasında olmalı")]
        public int? PreparationTimeMinutes { get; set; }

        [Range(1, 20, ErrorMessage = "1-20 arasında olmalı")]
        public int Servings { get; set; } = 4;

        public string? Difficulty { get; set; } = "Kolay";
        public int? CategoryId { get; set; }
        public List<string> MealTags { get; set; } = new();

        [StringLength(4000, ErrorMessage = "En fazla 4000 karakter")]
        public string? Instructions { get; set; }

        public string? ImageUrl { get; set; }
    }
}
