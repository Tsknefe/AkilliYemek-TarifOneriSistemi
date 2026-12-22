using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Services;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;

namespace AkilliYemekTarifOneriSistemi.Models.ViewModels
{
    public sealed record PriceCard(Ingredient Ingredient, string Aisle, IReadOnlyList<Offer> Offers);

    public sealed record PriceBoard(
        string? Query, string? Aisle, IReadOnlyList<string> Aisles, IReadOnlyList<PriceCard> Cards, IReadOnlyList<MarketRank> Ranks, HalBulletin Hal, FeedState Feed);

    public sealed record FeedState(FeedStatus Now, DateTime? Last);
}
