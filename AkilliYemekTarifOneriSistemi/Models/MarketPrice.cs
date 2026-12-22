using System.ComponentModel.DataAnnotations;

namespace AkilliYemekTarifOneriSistemi.Models
{
    /// Kaynaktan çekilen market fiyatı. Her market ve malzeme için tek kayıt olur (UserId "kaynak"), yenisi eskisinin yerine geçer. PackText ürünün marketteki adıdır.
    public class MarketPrice
    {
        public int Id { get; set; }
        [StringLength(450)] public string UserId { get; set; } = string.Empty;
        public int IngredientId { get; set; }
        public Ingredient Ingredient { get; set; } = null!;
        [StringLength(30)] public string Market { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public double PackGrams { get; set; }
        [StringLength(40)] public string PackText { get; set; } = string.Empty;
        public bool ByWeight { get; set; }
        public DateTime SeenAt { get; set; }
    }

    /// Plandan değiştirilen veya çıkarılan tarif. Sonraki planlarda daha geride kalır.
    public class MealSkip
    {
        [StringLength(450)] public string UserId { get; set; } = string.Empty;
        public int RecipeId { get; set; }
        public Recipe Recipe { get; set; } = null!;
        public int Count { get; set; }
        public DateTime LastAt { get; set; }
    }
}
