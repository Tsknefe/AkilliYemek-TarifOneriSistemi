using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace AkilliYemekTarifOneriSistemi.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public class RegisterModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public RegisterModel(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [BindProperty] public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "E-posta gir"), EmailAddress(ErrorMessage = "Geçerli bir e-posta gir")]
            public string Email { get; set; } = "";

            [Required(ErrorMessage = "Şifre gir"), DataType(DataType.Password)]
            public string Password { get; set; } = "";

            [Required(ErrorMessage = "Şifreyi tekrar gir"), DataType(DataType.Password)]
            [Compare(nameof(Password), ErrorMessage = "Şifreler aynı değil")]
            public string ConfirmPassword { get; set; } = "";
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            var user = new IdentityUser { UserName = Input.Email, Email = Input.Email };
            var result = await _userManager.CreateAsync(user, Input.Password);
            if (result.Succeeded)
            {
                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToAction("Edit", "UserProfile", new { area = "" });
            }

            foreach (var text in result.Errors.Select(e => e.Description).Distinct()) ModelState.AddModelError("", text);
            return Page();
        }
    }
}
