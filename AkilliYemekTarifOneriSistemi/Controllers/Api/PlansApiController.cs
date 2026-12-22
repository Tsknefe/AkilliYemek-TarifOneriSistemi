using System.Globalization;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Implementations;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Controllers.Api
{
    [Route("api/v1/plans")]
    public class PlansApiController : ApiBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWeeklyPlanService _plans;
        private readonly IPriceService _prices;

        public PlansApiController(ApplicationDbContext context, IWeeklyPlanService plans, IPriceService prices)
        {
            _context = context;
            _plans = plans;
            _prices = prices;
        }

        [HttpGet]
        public Task<List<PlanSummaryDto>> List() => _context.WeeklyPlans.Where(p => p.UserId == UserId)
            .OrderByDescending(p => p.StartDate)
            .Select(p => new PlanSummaryDto(p.Id, p.Title ?? "Haftalık plan", p.StartDate, p.Persons)).ToListAsync();

        [HttpGet("{id:int}")]
        public async Task<ActionResult<PlanDto>> Get(int id) =>
            await _plans.GetAsync(UserId, id) is { } p ? ApiMap.Plan(p) : NotFound();

        [HttpPost]
        public async Task<ActionResult<PlanDto>> Create(PlanRequest body)
        {
            var id = await _plans.SaveAsync(UserId, body.StartDate ?? DateTime.Today, Random.Shared.Next(1, 1_000_000), body.Persons, body.WithSnack);
            if (id == null) return Problem("Diyet ve alerji bilgilerine uyan yeterli tarif bulunamadı.", statusCode: 422);
            return ApiMap.Plan((await _plans.GetAsync(UserId, id.Value))!);
        }

        [HttpPost("items/{itemId:int}/swap")]
        public async Task<ActionResult<PlanDto>> Swap(int itemId)
        {
            if (!await _plans.SwapMealAsync(UserId, itemId)) return NotFound();
            var planId = await _context.WeeklyPlanItems.Where(i => i.Id == itemId).Select(i => i.WeeklyPlanId).FirstAsync();
            return ApiMap.Plan((await _plans.GetAsync(UserId, planId))!);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id) =>
            await _context.WeeklyPlans.Where(p => p.Id == id && p.UserId == UserId).ExecuteDeleteAsync() > 0 ? NoContent() : NotFound();

        [HttpGet("{id:int}/shopping")]
        public async Task<ActionResult<List<ShoppingItemDto>>> Shopping(int id)
        {
            var plan = await _plans.GetAsync(UserId, id);
            if (plan == null) return NotFound();
            var items = ShoppingListBuilder.Build(plan);
            var offers = (await _prices.GetOffersAsync(items.Select(i => i.IngredientId).ToList())).ToLookup(o => o.IngredientId);
            return items.Select(i =>
            {
                var list = offers[i.IngredientId].Select(o => new OfferDto(o.Market, (double)o.CostOf(i.TotalGrams).Cost, Math.Round((double)o.PerKg, 2), o.SeenAt))
                    .OrderBy(o => o.Cost).ToList();
                var (amount, unit) = PackSizes.For(IngredientCatalog.ClassifyCached(i.IngredientName).Head);
                return new ShoppingItemDto(i.IngredientId, i.IngredientName, i.Aisle, i.DisplayText, i.UsedInRecipes,
                    list.Count == 0 ? null : $"En ucuz {list[0].Market}, {list[0].Cost.ToString("N2", CultureInfo.GetCultureInfo("tr-TR"))} ₺", list, amount, unit);
            }).ToList();
        }
    }
}
