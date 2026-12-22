using System.Globalization;
using System.Security.Claims;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Models.ViewModels;
using AkilliYemekTarifOneriSistemi.Services;
using AkilliYemekTarifOneriSistemi.Services.Ai;
using AkilliYemekTarifOneriSistemi.Services.Implementations;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Controllers
{
    [Authorize]
    public class PricesController : Controller
    {
        private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
        private readonly ApplicationDbContext _context;
        private readonly IPriceService _prices;
        private readonly IWeeklyPlanService _plans;
        private readonly IHalPriceClient _hal;
        private readonly IMarketPriceFeed _feed;

        public PricesController(ApplicationDbContext context, IPriceService prices, IWeeklyPlanService plans, IHalPriceClient hal, IMarketPriceFeed feed)
        {
            _context = context;
            _prices = prices;
            _plans = plans;
            _hal = hal;
            _feed = feed;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        /// Tariflerde geçen, satın alınan malzemeler.
        private async Task<List<Ingredient>> BoughtAsync() => (await _context.Ingredients.AsNoTracking()
                .Where(i => _context.RecipeIngredients.Any(ri => ri.IngredientId == i.Id)).ToListAsync())
            .Where(i => i.CatalogHead()?.Name != "Su").OrderBy(i => i.Name, StringComparer.Create(Tr, true)).ToList();

        private static string AisleOf(Ingredient i) => i.CatalogHead()?.Aisle ?? i.Aisle ?? "Diğer";

        public async Task<IActionResult> Index(string? q, string? aisle)
        {
            var all = await BoughtAsync();
            var offers = await _prices.GetOffersAsync(all.Select(i => i.Id).ToList());
            var byItem = offers.ToLookup(o => o.IngredientId);
            var key = TurkishText.Fold(q);
            var hal = await _hal.GetAsync();
            var cards = all.Where(i => (key.Length == 0 || TurkishText.Fold(i.Name).Contains(key)) && (string.IsNullOrEmpty(aisle) || AisleOf(i) == aisle))
                .Select(i => new PriceCard(i, AisleOf(i), byItem[i.Id].OrderBy(o => o.PerKg).ToList()))
                .OrderByDescending(c => c.Offers.Count > 0).ThenByDescending(c => c.Ingredient.CatalogHead() is { } h && hal.PerKg.ContainsKey(h.Name)).ToList();
            return View(new PriceBoard(q, aisle, all.Select(AisleOf).Distinct().Order(StringComparer.Create(Tr, true)).ToList(), cards, PriceService.Rank(offers), hal,
                new FeedState(_feed.Status, offers.Count == 0 ? null : offers.Max(o => o.SeenAt))));
        }

        public async Task<IActionResult> Item(int id, int? planId)
        {
            var ingredient = await _context.Ingredients.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
            if (ingredient == null) return NotFound();
            ViewBag.PlanId = planId;
            ViewBag.Ingredient = ingredient;
            if (planId is { } p && await _plans.GetAsync(UserId, p) is { } plan)
                ViewBag.Need = ShoppingListBuilder.Build(plan).FirstOrDefault(x => x.IngredientId == id);
            return PartialView("_Item", await _prices.ForItemAsync(id));
        }

        /// Kullanıcı düğmeye basınca internette arar. Sonuç saklanmaz.
        [HttpPost, EnableRateLimiting("ai"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Search(int id, [FromServices] IWebSearch web, [FromServices] IWebSearchSwitch search, CancellationToken ct)
        {
            var name = await _context.Ingredients.Where(i => i.Id == id).Select(i => i.Name).FirstOrDefaultAsync(ct);
            if (name == null || !await search.IsOnAsync()) return NotFound();
            return PartialView("_Ara", await web.PricesAsync(name, ct));
        }

        /// Açık sayfa, okuma bitene kadar buraya sorar.
        public IActionResult Status() => Json(new { _feed.Status.Working, _feed.Status.Done, _feed.Status.Total });
    }
}
