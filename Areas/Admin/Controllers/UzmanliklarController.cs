using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Hizmetler;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[AutoValidateAntiforgeryToken]
public sealed class UzmanliklarController(IUzmanlikYonetimi yonetim) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken iptal) => View(await yonetim.ListeleAsync(iptal));

    [HttpGet]
    public IActionResult Create() => View(new UzmanlikForm());

    [HttpPost]
    public Task<IActionResult> Create(UzmanlikForm form, CancellationToken iptal) => KaydetAsync(null, form, nameof(Create), iptal);

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken iptal)
    {
        var kayit = await yonetim.GetirAsync(id, iptal);
        return kayit is null ? NotFound() : View(new UzmanlikForm { Ad = kayit.Ad });
    }

    [HttpPost]
    public Task<IActionResult> Edit(int id, UzmanlikForm form, CancellationToken iptal) => KaydetAsync(id, form, nameof(Edit), iptal);

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken iptal)
    {
        var kayit = await yonetim.GetirAsync(id, iptal);
        return kayit is null ? NotFound() : View(kayit);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken iptal)
    {
        var kayit = await yonetim.GetirAsync(id, iptal);
        return kayit is null ? NotFound() : View(kayit);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> SilOnayla(int id, CancellationToken iptal)
    {
        var sonuc = await yonetim.SilAsync(id, iptal);
        if (sonuc.KayitBulunamadi) return NotFound();
        if (sonuc.Hata is not null)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata);
            return await Delete(id, iptal);
        }

        TempData["Bildirim"] = "Uzmanlık silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> KaydetAsync(int? id, UzmanlikForm form, string gorunum, CancellationToken iptal)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await yonetim.KaydetAsync(id, form.Ad, iptal);
            if (sonuc.KayitBulunamadi) return NotFound();
            if (sonuc.Hata is null)
            {
                TempData["Bildirim"] = id.HasValue ? "Uzmanlık güncellendi." : "Uzmanlık eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata);
        }

        return View(gorunum, form);
    }
}
