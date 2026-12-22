namespace AkilliYemekTarifOneriSistemi.Models
{
    public class ShoppingListItem
    {
        public int IngredientId { get; set; }
        public string IngredientName { get; set; } = string.Empty;
        public string Aisle { get; set; } = "Diğer";
        public double TotalGrams { get; set; }
        public decimal DisplayAmount { get; set; }
        public string DisplayUnit { get; set; } = "g";
        public string? Unmeasured { get; set; }
        public List<string> UsedInRecipes { get; set; } = new();

        public string DisplayText => Unmeasured != null && TotalGrams <= 0
            ? Unmeasured
            : $"{DisplayAmount.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"))} {DisplayUnit}"
              + (Unmeasured != null ? $" + {Unmeasured}" : "");
    }
}
