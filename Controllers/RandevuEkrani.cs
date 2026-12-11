using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.Kimlik;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[AutoValidateAntiforgeryToken]
public abstract class RandevuEkrani(IRandevuYonetimi yonetim) : Controller
{
    protected IRandevuYonetimi Yonetim { get; } = yonetim;
    protected abstract string Rol { get; }
    protected const string Gorunumler = "~/Views/Randevu/";

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        // Ortak servis önceliğiyle aynı rol kapsamını kullan.
        if ((Rol != KullaniciRolleri.Admin && User.IsInRole(KullaniciRolleri.Admin)) ||
            (Rol == KullaniciRolleri.Uye && User.IsInRole(KullaniciRolleri.Veteriner)))
        {
            context.Result = Forbid();
        }
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] RandevuFiltreForm filtre, CancellationToken iptal)
    {
        var sorgu = filtre.Donustur();
        if (!ModelState.IsValid || sorgu is null)
            ModelState.AddModelError(string.Empty, "Geçerli filtre değerleri ve tarih aralığı girin.");

        var kayitlar = ModelState.IsValid && sorgu is not null
            ? await Yonetim.ListeleAsync(User, sorgu, iptal) : [];
        var secenekler = await Yonetim.SecenekleriGetirAsync(User, false, iptal);
        return View(Gorunumler + "Index.cshtml", new RandevuListesiViewModel(kayitlar, filtre, secenekler, Rol));
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id, CancellationToken iptal)
    {
        var kayit = await Yonetim.GetirAsync(User, id, iptal);
        return kayit is null ? NotFound() :
            View(Gorunumler + "Details.cshtml", new RandevuDetayViewModel(kayit, Rol, DateTime.UtcNow));
    }

    protected async Task<IActionResult> SonucuGosterAsync(int id, IslemSonucu sonuc, string bildirim, CancellationToken iptal)
    {
        if (sonuc.KayitBulunamadi) return NotFound();
        if (sonuc.Hata is not null)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata);
            return await Details(id, iptal);
        }
        TempData["Bildirim"] = bildirim;
        return RedirectToAction(nameof(Details), new { id });
    }

    protected async Task<IActionResult> KararVerAsync(int id, RandevuDurumu durum, CancellationToken iptal) =>
        await SonucuGosterAsync(id, await Yonetim.DurumuDegistirAsync(User, id, durum, null, iptal),
            durum == RandevuDurumu.Onaylandi ? "Randevu onaylandı." : "Randevu reddedildi.", iptal);
}
