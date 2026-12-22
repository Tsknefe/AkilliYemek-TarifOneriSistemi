using System.Security.Claims;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models.ViewModels;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AkilliYemekTarifOneriSistemi.Controllers
{
    [Authorize]
    public class UserProfileController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IHealthProfileService _health;
        private readonly IUserFoodService _food;

        public UserProfileController(ApplicationDbContext context, IHealthProfileService health, IUserFoodService food)
        {
            _context = context;
            _health = health;
            _food = food;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index()
        {
            var profile = await _health.GetProfileAsync(UserId);
            if (profile == null) return RedirectToAction(nameof(Edit));

            return View(new ProfileSummaryViewModel
            {
                Profile = profile,
                Health = _health.Summarize(profile),
                Avoiding = FoodLabels.Describe(profile.AllergenGroups)
                    .Concat((await _food.GetAllergiesAsync(UserId)).Select(a => a.Ingredient.Name)).ToList()
            });
        }

        public async Task<IActionResult> Edit()
        {
            var p = await _health.GetOrCreateProfileAsync(UserId);
            return View(new UserProfileEditViewModel
            {
                Age = p.Age, HeightCm = p.HeightCm, WeightKg = p.WeightKg, Gender = p.Gender, ActivityLevel = p.ActivityLevel,
                Goal = p.Goal, DietType = DietRules.Normalize(p.DietType), HouseholdSize = p.HouseholdSize
            });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(UserProfileEditViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var p = await _health.GetOrCreateProfileAsync(UserId);
            (p.Age, p.HeightCm, p.WeightKg, p.Gender, p.ActivityLevel, p.Goal, p.HouseholdSize) =
                (model.Age, model.HeightCm, model.WeightKg, model.Gender, model.ActivityLevel, model.Goal, model.HouseholdSize);
            p.DietType = DietRules.Normalize(model.DietType);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Profilin kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Password() => View();

        [HttpPost]
        public async Task<IActionResult> Password(
            string? current, string? next,
            [FromServices] UserManager<IdentityUser> userManager, [FromServices] SignInManager<IdentityUser> signIn)
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var result = await userManager.ChangePasswordAsync(user, current ?? "", next ?? "");
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
                return View();
            }
            await signIn.RefreshSignInAsync(user);
            TempData["SuccessMessage"] = "Şifren değiştirildi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
