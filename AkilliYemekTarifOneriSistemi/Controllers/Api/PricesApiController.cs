using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AkilliYemekTarifOneriSistemi.Controllers.Api
{
    [Route("api/v1/prices")]
    public class PricesApiController : ApiBase
    {
        private readonly IPriceService _prices;

        public PricesApiController(IPriceService prices) => _prices = prices;

        [HttpGet("markets")]
        public IReadOnlyList<string> Markets() => Baskets.Markets;

        [HttpPost]
        public async Task<IActionResult> Add(PriceRequest body) =>
            await _prices.AddAsync(UserId, body.IngredientId, body.Market, body.Price, body.Amount, body.Unit) is { } error
                ? Problem(error, statusCode: 422) : NoContent();
    }
}
