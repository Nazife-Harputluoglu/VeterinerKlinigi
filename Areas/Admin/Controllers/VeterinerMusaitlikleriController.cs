using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Hizmetler;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[AutoValidateAntiforgeryToken]
public sealed class VeterinerMusaitlikleriController(IMusaitlikYonetimi yonetim, IVeterinerYonetimi veterinerler) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? veterinerId, CancellationToken iptal)
    {
        await SecenekleriYukleAsync(iptal, veterinerId);
        return View(await yonetim.ListeleAsync(veterinerId, iptal));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? veterinerId, CancellationToken iptal)
    {
        await SecenekleriYukleAsync(iptal);
        return View(new MusaitlikForm { VeterinerId = veterinerId });
    }

    [HttpPost]
    public Task<IActionResult> Create(MusaitlikForm form, CancellationToken iptal) => KaydetAsync(null, form, nameof(Create), iptal);

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken iptal)
    {
        var kayit = await yonetim.GetirAsync(id, iptal);
        if (kayit is null) return NotFound();
        await SecenekleriYukleAsync(iptal);
        return View(MusaitlikForm.Kayittan(kayit));
    }

    [HttpPost]
    public Task<IActionResult> Edit(int id, MusaitlikForm form, CancellationToken iptal) => KaydetAsync(id, form, nameof(Edit), iptal);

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

        TempData["Bildirim"] = "Müsaitlik silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> KaydetAsync(int? id, MusaitlikForm form, string gorunum, CancellationToken iptal)
    {
        if (ModelState.IsValid)
        {
            if (form.DakikalariAl(out var baslangic, out var bitis))
            {
                var sonuc = await yonetim.KaydetAsync(id, form.VeterinerId!.Value, form.Tarih!.Value, baslangic, bitis, iptal);
                if (sonuc.KayitBulunamadi) return NotFound();
                if (sonuc.Hata is null)
                {
                    TempData["Bildirim"] = id.HasValue ? "Müsaitlik güncellendi." : "Müsaitlik eklendi.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, sonuc.Hata);
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Saatleri SS:DD biçiminde girin.");
            }
        }

        await SecenekleriYukleAsync(iptal);
        return View(gorunum, form);
    }

    private async Task SecenekleriYukleAsync(CancellationToken iptal, int? secili = null)
    {
        ViewBag.Veterinerler = (await veterinerler.ListeleAsync(null, null, null, null, iptal))
            .Select(kayit => new SelectListItem(
                kayit.AdSoyad + (kayit.AktifMi ? "" : " (Pasif)"), kayit.Id.ToString(), kayit.Id == secili)).ToList();
    }
}
