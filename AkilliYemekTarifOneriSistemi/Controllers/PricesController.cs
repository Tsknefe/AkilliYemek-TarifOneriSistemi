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
        private readonly IReceiptReader _receipts;

        public PricesController(ApplicationDbContext context, IPriceService prices, IWeeklyPlanService plans, IHalPriceClient hal, IReceiptReader receipts)
        {
            _context = context;
            _prices = prices;
            _plans = plans;
            _hal = hal;
            _receipts = receipts;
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
            var cards = all.Where(i => (key.Length == 0 || TurkishText.Fold(i.Name).Contains(key)) && (string.IsNullOrEmpty(aisle) || AisleOf(i) == aisle))
                .Select(i => new PriceCard(i, AisleOf(i), byItem[i.Id].OrderBy(o => o.PerKg).ToList()))
                .OrderByDescending(c => c.Offers.Count > 0).ToList();
            return View(new PriceBoard(q, aisle, all.Select(AisleOf).Distinct().Order(StringComparer.Create(Tr, true)).ToList(), cards, PriceService.Rank(offers), await _hal.GetAsync()));
        }

        public async Task<IActionResult> Item(int id, int? planId)
        {
            var ingredient = await _context.Ingredients.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
            if (ingredient == null) return NotFound();
            ViewBag.PlanId = planId;
            ViewBag.Ingredient = ingredient;
            ViewBag.UserId = UserId;
            if (planId is { } p && await _plans.GetAsync(UserId, p) is { } plan)
                ViewBag.Need = ShoppingListBuilder.Build(plan).FirstOrDefault(x => x.IngredientId == id);
            return PartialView("_Item", await _prices.HistoryAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> Add(int ingredientId, int? planId, string? market, string? price, string? amount, string? unit)
        {
            var error = await SaveAsync(ingredientId, market, price, amount, unit);
            if (error != null) TempData["ErrorMessage"] = "Fiyat kaydedilmedi. " + error;
            else TempData["SuccessMessage"] = "Fiyat kaydedildi.";
            return Back(planId);
        }

        [HttpPost]
        public async Task<IActionResult> Remove(int id, int? planId)
        {
            await _prices.RemoveAsync(UserId, id);
            return Back(planId);
        }

        public async Task<IActionResult> Entry(int? planId) => View(await FormAsync(planId));

        [HttpPost]
        [RequestFormLimits(ValueCountLimit = 5000)]
        public async Task<IActionResult> Entry(PriceEntryForm form)
        {
            ModelState.Clear();
            var filled = form.Rows.Where(r => !string.IsNullOrWhiteSpace(r.Price)).ToList();
            string? problem = !Baskets.Markets.Contains(form.Market) ? "Hangi marketin fiyatları olduğunu seç."
                : filled.Count == 0 ? "En az bir malzemenin fiyatını yaz." : null;

            var saved = 0;
            if (problem == null)
            {
                foreach (var row in filled)
                {
                    row.Error = await SaveAsync(row.IngredientId, form.Market, row.Price, row.Amount, row.Unit);
                    if (row.Error == null) saved++;
                }
                if (saved == filled.Count)
                {
                    TempData["SuccessMessage"] = $"{form.Market} için {saved} fiyat kaydedildi.";
                    return Back(form.PlanId);
                }
                problem = $"{saved} fiyat kaydedildi, {filled.Count - saved} satırı düzeltmen gerekiyor.";
            }

            // Kaydedilemeyen satırlar yazıldığı gibi geri gelir.
            var view = await FormAsync(form.PlanId);
            view.Market = form.Market;
            foreach (var bad in filled.Where(r => saved == 0 || r.Error != null))
            {
                if (view.Rows.FirstOrDefault(r => r.IngredientId == bad.IngredientId) is not { } row) continue;
                (row.Price, row.Amount, row.Unit, row.Error) = (bad.Price, bad.Amount, bad.Unit, bad.Error);
            }
            view.Rows = view.Rows.OrderByDescending(r => r.Price != null).ToList();
            ModelState.AddModelError("", problem);
            return View(view);
        }

        [HttpPost]
        [EnableRateLimiting("ai")]
        [RequestSizeLimit(RecipeImages.MaxBytes + 100_000)]
        public async Task<IActionResult> Receipt(IFormFile? photo, int? planId, CancellationToken ct)
        {
            var form = await FormAsync(planId);
            ReceiptResult? result = null;
            if (photo is { Length: > 0 and <= RecipeImages.MaxBytes })
            {
                using var memory = new MemoryStream();
                await photo.CopyToAsync(memory, ct);
                result = await _receipts.ReadAsync(memory.ToArray(), ct);
            }
            ModelState.Clear();
            if (result == null || result.Items.Count == 0)
            {
                ModelState.AddModelError("", "Fişten fiyat okunamadı. Fişi düz ve aydınlık çek (JPG, PNG veya WebP, en fazla 5 MB) ya da fiyatları elle yaz.");
                return View(nameof(Entry), form);
            }

            var names = await _context.Ingredients.AsNoTracking().ToDictionaryAsync(i => i.Id, ct);
            foreach (var m in result.Items)
            {
                var row = form.Rows.FirstOrDefault(r => r.IngredientId == m.IngredientId);
                if (row == null) form.Rows.Add(row = Row(names[m.IngredientId], null));
                (row.Price, row.Amount, row.Unit) = (Text(m.Price), Text(m.Amount), m.Unit);
            }
            (form.Market, form.Unknown, form.FromReceipt) = (result.Market, result.Unknown, true);
            form.Rows = form.Rows.OrderByDescending(r => r.Price != null).ToList();
            return View(nameof(Entry), form);
        }

        private static string Text(double v) => v.ToString("0.##", Tr);

        private Task<string?> SaveAsync(int ingredientId, string? market, string? price, string? amount, string? unit)
        {
            UnitConverter.TryParseQuantity(price, out var lira);
            UnitConverter.TryParseQuantity(amount, out var quantity);
            return _prices.AddAsync(UserId, ingredientId, market, (decimal)Math.Min(lira, 1_000_000), quantity, unit);
        }

        private static PriceEntryRow Row(Ingredient i, string? need)
        {
            var (amount, unit) = PackSizes.For(i.CatalogHead());
            return new PriceEntryRow { IngredientId = i.Id, Name = i.Name, Aisle = AisleOf(i), Need = need, Amount = Text(amount), Unit = unit };
        }

        private async Task<PriceEntryForm> FormAsync(int? planId)
        {
            var form = new PriceEntryForm { CanReadReceipt = _receipts.Enabled };
            if (planId is { } id && await _plans.GetAsync(UserId, id) is { } plan)
            {
                form.PlanId = id;
                var need = ShoppingListBuilder.Build(plan);
                var ids = need.Select(n => n.IngredientId).ToList();
                var found = await _context.Ingredients.AsNoTracking().Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id);
                form.Rows = need.Where(n => found.ContainsKey(n.IngredientId)).Select(n => Row(found[n.IngredientId], n.DisplayText)).ToList();
            }
            else form.Rows = (await BoughtAsync()).Select(i => Row(i, null)).OrderBy(r => r.Aisle, StringComparer.Create(Tr, true)).ToList();
            return form;
        }

        private IActionResult Back(int? planId) => planId is { } id
            ? RedirectToAction("ShoppingList", "WeeklyPlans", new { id }) : RedirectToAction(nameof(Index));
    }
}
