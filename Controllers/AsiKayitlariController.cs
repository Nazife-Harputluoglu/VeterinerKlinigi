using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.Kimlik;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Policy = KullaniciRolleri.Uye)]
public sealed class AsiKayitlariController(
    IAsiKaydiYonetimi yonetim, IEvcilHayvanYonetimi hayvanYonetimi, UserManager<IdentityUser> hesaplar) : Controller
{
    private string SahipId { get; set; } = string.Empty;

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var id = hesaplar.GetUserId(User);
        if (string.IsNullOrEmpty(id) || User.IsInRole(KullaniciRolleri.Admin) || User.IsInRole(KullaniciRolleri.Veteriner))
        {
            context.Result = Forbid();
            return;
        }
        SahipId = id;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AsiFiltreForm filtre, CancellationToken iptal)
    {
        if (ModelState.GetFieldValidationState(nameof(filtre.EvcilHayvanId)) == ModelValidationState.Invalid)
        {
            return NotFound();
        }

        var sorgu = filtre.Donustur();
        if (sorgu is null)
        {
            ModelState.AddModelError(string.Empty, "Geçerli bir tarih aralığı girin.");
        }

        var hayvanlar = await hayvanYonetimi.ListeleAsync(SahipId, null, null, iptal);
        var kayitlar = await yonetim.UyeListeleAsync(SahipId,
            sorgu ?? new(filtre.EvcilHayvanId, null, null, null), iptal);
        if (kayitlar is null)
        {
            return NotFound();
        }

        var secenekler = hayvanlar.Select(hayvan => new AsiHayvanSecenegi(hayvan.Id, hayvan.Ad, "")).ToList();
        return View(new AsiListesiViewModel(filtre, ModelState.IsValid ? kayitlar : [],
            secenekler, EvcilHayvanYonetimi.Bugun));
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id, CancellationToken iptal)
    {
        var kayit = await yonetim.UyeGetirAsync(SahipId, id, iptal);
        return kayit is null ? NotFound() : View(new AsiDetayViewModel(kayit, EvcilHayvanYonetimi.Bugun));
    }
}
