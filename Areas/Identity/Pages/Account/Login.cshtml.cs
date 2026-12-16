using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VeterinerKlinigi.Kimlik;

namespace VeterinerKlinigi.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class LoginModel(
    SignInManager<IdentityUser> oturumYoneticisi,
    UserManager<IdentityUser> kullaniciYoneticisi) : PageModel
{
    [BindProperty]
    public GirisBilgileri Girdi { get; set; } = new();

    public string? DonusAdresi { get; private set; }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        DonusAdresi = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        DonusAdresi = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var kullanici = await kullaniciYoneticisi.FindByNameAsync(Girdi.Eposta.Trim());
        if (kullanici is not null)
        {
            var sonuc = await oturumYoneticisi.PasswordSignInAsync(
                kullanici, Girdi.Parola, Girdi.BeniHatirla, lockoutOnFailure: true);

            if (sonuc.Succeeded || sonuc.RequiresTwoFactor)
            {
                var hedef = DonusAdresi;
                if (hedef is null && await kullaniciYoneticisi.IsInRoleAsync(kullanici, KullaniciRolleri.Admin))
                {
                    hedef = Url.RouteUrl("admin", new { area = "Admin", controller = "Home", action = "Index" });
                }
                else if (hedef is null && await kullaniciYoneticisi.IsInRoleAsync(kullanici, KullaniciRolleri.Veteriner))
                {
                    hedef = Url.Action("GenelBakis", "VeterinerRandevulari", new { area = "" });
                }

                hedef ??= Url.Content("~/");
                if (sonuc.RequiresTwoFactor)
                {
                    return RedirectToPage("./LoginWith2fa", new { ReturnUrl = hedef, RememberMe = Girdi.BeniHatirla });
                }

                return LocalRedirect(hedef);
            }
        }

        ModelState.AddModelError(string.Empty, "Giriş yapılamadı. Bilgilerinizi kontrol edip tekrar deneyin.");
        return Page();
    }

    public class GirisBilgileri
    {
        [Required(ErrorMessage = "{0} zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [StringLength(256, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "E-posta")]
        public string Eposta { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} zorunludur.")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola")]
        public string Parola { get; set; } = string.Empty;

        [Display(Name = "Beni hatırla")]
        public bool BeniHatirla { get; set; }
    }
}
