namespace AkilliYemekTarifOneriSistemi.Models
{
    public class RecipeRating
    {
        public string UserId { get; set; } = string.Empty;
        public int RecipeId { get; set; }
        public Recipe Recipe { get; set; } = null!;
        public int Score { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
