using System.Globalization;

namespace AkilliYemekTarifOneriSistemi.Models
{
    public class RecipeIngredient
    {
        public int Id { get; set; }
        public int RecipeId { get; set; }
        public int IngredientId { get; set; }
        public string Quantity { get; set; } = string.Empty;
        public double CalculatedGrams { get; set; }
        public decimal Amount { get; set; }
        public string? Unit { get; set; }
        public string? Note { get; set; }

        public Recipe Recipe { get; set; } = null!;
        public Ingredient Ingredient { get; set; } = null!;

        /// Kabuk, kemik ve sap çıktıktan sonra tabağa giren ağırlık. Kaşık ve bardakla ölçülen malzeme zaten ayıklanmış sayılır.
        public double EdibleGrams =>
            CalculatedGrams * (Domain.TurkishText.Fold(Unit) is "g" or "gr" or "gram" or "kg" or "adet" or "tane" or "demet" or "dis"
                ? Ingredient.CatalogHead()?.Edible ?? 1 : 1);

        public void SetAmount(double quantity, string unit, Ingredient ingredient)
        {
            Amount = Math.Round((decimal)quantity, 2);
            Quantity = Amount.ToString("0.##", CultureInfo.InvariantCulture);
            Unit = unit.Trim();

            var head = ingredient.CatalogHead();
            if (ingredient.PieceGrams is > 0 && Domain.TurkishText.Fold(unit) is "adet" or "tane")
                CalculatedGrams = quantity * (ingredient.PieceGrams ?? 0);
            else
                CalculatedGrams = Domain.UnitConverter.ToGrams(quantity, unit, head) ?? 0;
        }
    }
}
