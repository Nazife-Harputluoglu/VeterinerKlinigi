using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Kimlik;

namespace VeterinerKlinigi.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel(
    UserManager<IdentityUser> kullaniciYoneticisi,
    SignInManager<IdentityUser> oturumYoneticisi,
    RoleManager<IdentityRole> rolYoneticisi,
    ApplicationDbContext veritabani,
    IConfiguration yapilandirma,
    ILogger<RegisterModel> gunluk) : PageModel
{
    [BindProperty]
    public KayitBilgileri Girdi { get; set; } = new();

    public string DonusAdresi { get; private set; } = "/";

    public void OnGet(string? returnUrl = null)
    {
        DonusAdresi = Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Content("~/");
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        OnGet(returnUrl);
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var eposta = Girdi.Eposta.Trim();
        if (string.Equals(eposta, yapilandirma["BaslangicAdmin:Eposta"]?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty, "Bu e-posta adresiyle kayıt olunamıyor.");
            return Page();
        }

        await using var islem = await veritabani.Database.BeginTransactionAsync();
        if (!await rolYoneticisi.RoleExistsAsync(KullaniciRolleri.Uye))
        {
            gunluk.LogError("Kayıt için gerekli Üye rolü bulunamadı.");
            ModelState.AddModelError(string.Empty, "Kayıt tamamlanamadı. Lütfen tekrar deneyin.");
            return Page();
        }

        var kullanici = new IdentityUser { UserName = eposta, Email = eposta };
        var sonuc = await kullaniciYoneticisi.CreateAsync(kullanici, Girdi.Parola);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors.Select(hata => hata.Description).Distinct())
            {
                ModelState.AddModelError(string.Empty, hata);
            }

            return Page();
        }

        sonuc = await kullaniciYoneticisi.AddToRoleAsync(kullanici, KullaniciRolleri.Uye);
        if (!sonuc.Succeeded)
        {
            gunluk.LogWarning("Üye rolü atanamadı. Hata kodları: {HataKodlari}",
                string.Join(", ", sonuc.Errors.Select(hata => hata.Code)));
            ModelState.AddModelError(string.Empty, "Kayıt tamamlanamadı. Lütfen tekrar deneyin.");
            return Page();
        }

        await islem.CommitAsync();
        await oturumYoneticisi.SignInAsync(kullanici, isPersistent: false);
        return LocalRedirect(DonusAdresi);
    }

    public class KayitBilgileri
    {
        [Required(ErrorMessage = "{0} zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [StringLength(256, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "E-posta")]
        public string Eposta { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "{0}, {2} ile {1} karakter arasında olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola")]
        public string Parola { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Compare(nameof(Parola), ErrorMessage = "Parolalar eşleşmiyor.")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola tekrarı")]
        public string ParolaTekrari { get; set; } = string.Empty;
    }
}
