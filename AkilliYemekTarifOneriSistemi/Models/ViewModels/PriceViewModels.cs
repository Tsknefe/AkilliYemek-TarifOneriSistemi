using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;

namespace AkilliYemekTarifOneriSistemi.Models.ViewModels
{
    public sealed record PriceCard(Ingredient Ingredient, string Aisle, IReadOnlyList<Offer> Offers);

    public sealed record PriceBoard(
        string? Query, string? Aisle, IReadOnlyList<string> Aisles, IReadOnlyList<PriceCard> Cards, IReadOnlyList<MarketRank> Ranks, HalBulletin Hal);

    public sealed class PriceEntryRow
    {
        public int IngredientId { get; set; }
        public string? Name { get; set; }
        public string? Aisle { get; set; }
        public string? Need { get; set; }
        public string? Price { get; set; }
        public string? Amount { get; set; }
        public string? Unit { get; set; }
        public string? Error { get; set; }
    }

    public sealed class PriceEntryForm
    {
        public int? PlanId { get; set; }
        public string? Market { get; set; }
        public List<PriceEntryRow> Rows { get; set; } = new();
        public List<string> Unknown { get; set; } = new();
        public bool FromReceipt { get; set; }
        public bool CanReadReceipt { get; set; }
    }
}
