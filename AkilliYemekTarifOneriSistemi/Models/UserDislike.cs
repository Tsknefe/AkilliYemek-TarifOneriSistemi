namespace AkilliYemekTarifOneriSistemi.Models
{
    public class UserDislike
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public int IngredientId { get; set; }
        public Ingredient Ingredient { get; set; } = null!;
    }
}
