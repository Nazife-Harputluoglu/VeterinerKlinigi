using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Hizmetler;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[AutoValidateAntiforgeryToken]
public sealed class HizmetlerController(IHizmetYonetimi hizmetYonetimi) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? ad, bool? aktif, CancellationToken iptal) =>
        View(new HizmetListesiViewModel(ad, aktif, await hizmetYonetimi.ListeleAsync(ad, aktif, iptal)));

    [HttpGet]
    public IActionResult Create() => View(new HizmetForm());

    [HttpPost]
    public Task<IActionResult> Create(HizmetForm form, CancellationToken iptal) =>
        KaydetAsync(null, form, nameof(Create), iptal);

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken iptal)
    {
        var hizmet = await hizmetYonetimi.GetirAsync(id, iptal);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken iptal)
    {
        var hizmet = await hizmetYonetimi.GetirAsync(id, iptal);
        return hizmet is null ? NotFound() : View(HizmetForm.Kayittan(hizmet));
    }

    [HttpPost]
    public Task<IActionResult> Edit(int id, HizmetForm form, CancellationToken iptal) =>
        KaydetAsync(id, form, nameof(Edit), iptal);

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken iptal)
    {
        var hizmet = await hizmetYonetimi.GetirAsync(id, iptal);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> SilOnayla(int id, CancellationToken iptal)
    {
        var sonuc = await hizmetYonetimi.SilAsync(id, iptal);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }

        if (sonuc.Hata is not null)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata);
            return await Delete(id, iptal);
        }

        TempData["Bildirim"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> KaydetAsync(int? id, HizmetForm form, string gorunum, CancellationToken iptal)
    {
        if (!ModelState.IsValid)
        {
            return View(gorunum, form);
        }

        if (!form.KurusDegeriniAl(out var kurus))
        {
            ModelState.AddModelError(nameof(HizmetForm.Ucret), "Ücret desteklenen üst sınırı aşıyor.");
            return View(gorunum, form);
        }

        var sonuc = await hizmetYonetimi.KaydetAsync(id, form.Ad, form.SureDakika!.Value, kurus, form.AktifMi, iptal);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }

        if (sonuc.Hata is not null)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata);
            return View(gorunum, form);
        }

        TempData["Bildirim"] = id.HasValue ? "Hizmet güncellendi." : "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }
}
