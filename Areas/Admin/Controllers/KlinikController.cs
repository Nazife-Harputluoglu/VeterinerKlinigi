using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Hizmetler;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[AutoValidateAntiforgeryToken]
public sealed class KlinikController(IKlinikYonetimi klinikYonetimi) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken iptal)
    {
        var klinik = await klinikYonetimi.GetirAsync(iptal);
        if (klinik is null)
        {
            return NotFound();
        }

        return View(new KlinikYonetimiViewModel(klinik.Ad, await klinikYonetimi.SaatleriGetirAsync(iptal)));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(CancellationToken iptal)
    {
        var klinik = await klinikYonetimi.GetirAsync(iptal);
        return klinik is null ? NotFound() : View(new KlinikForm { Ad = klinik.Ad });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(KlinikForm form, CancellationToken iptal)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var sonuc = await klinikYonetimi.AdGuncelleAsync(form.Ad, iptal);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }

        if (sonuc.Hata is not null)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata);
            return View(form);
        }

        TempData["Bildirim"] = "Klinik adı güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
