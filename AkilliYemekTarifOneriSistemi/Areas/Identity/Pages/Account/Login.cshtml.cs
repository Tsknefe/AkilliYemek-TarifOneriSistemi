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
    public class LoginModel : PageModel
    {
        private readonly SignInManager<IdentityUser> _signInManager;

        public LoginModel(SignInManager<IdentityUser> signInManager) => _signInManager = signInManager;

        [BindProperty] public InputModel Input { get; set; } = new();
        [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "E-posta gir"), EmailAddress(ErrorMessage = "Geçerli bir e-posta gir")]
            public string Email { get; set; } = "";

            [Required(ErrorMessage = "Şifre gir"), DataType(DataType.Password)]
            public string Password { get; set; } = "";

            public bool RememberMe { get; set; }
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            var result = await _signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded) return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "~/");

            ModelState.AddModelError("", result.IsLockedOut
                ? "Çok fazla hatalı deneme yapıldı. 10 dakika sonra tekrar dene."
                : "E-posta veya şifre hatalı.");
            return Page();
        }
    }
}
