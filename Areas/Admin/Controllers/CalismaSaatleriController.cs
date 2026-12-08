using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Hizmetler;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[AutoValidateAntiforgeryToken]
public sealed class CalismaSaatleriController(IKlinikYonetimi klinikYonetimi) : Controller
{
    [HttpGet]
    public IActionResult Create() => View(new CalismaSaatiForm());

    [HttpPost]
    public Task<IActionResult> Create(CalismaSaatiForm form, CancellationToken iptal) =>
        KaydetAsync(null, form, nameof(Create), iptal);

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken iptal)
    {
        var saat = await klinikYonetimi.SaatGetirAsync(id, iptal);
        return saat is null ? NotFound() : View(CalismaSaatiForm.Kayittan(saat));
    }

    [HttpPost]
    public Task<IActionResult> Edit(int id, CalismaSaatiForm form, CancellationToken iptal) =>
        KaydetAsync(id, form, nameof(Edit), iptal);

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken iptal)
    {
        var saat = await klinikYonetimi.SaatGetirAsync(id, iptal);
        return saat is null ? NotFound() : View(saat);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> SilOnayla(int id, CancellationToken iptal)
    {
        var sonuc = await klinikYonetimi.SaatSilAsync(id, iptal);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }

        if (sonuc.Hata is not null)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata);
            return await Delete(id, iptal);
        }

        TempData["Bildirim"] = "Çalışma aralığı silindi.";
        return RedirectToAction("Index", "Klinik");
    }

    private async Task<IActionResult> KaydetAsync(int? id, CalismaSaatiForm form, string gorunum, CancellationToken iptal)
    {
        if (!ModelState.IsValid)
        {
            return View(gorunum, form);
        }

        if (!form.DakikalariAl(out var baslangic, out var bitis))
        {
            ModelState.AddModelError(string.Empty, "Çalışma saatlerini SS:DD biçiminde girin.");
            return View(gorunum, form);
        }

        var sonuc = await klinikYonetimi.SaatKaydetAsync(id, form.Gun!.Value, baslangic, bitis, iptal);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }

        if (sonuc.Hata is not null)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata);
            return View(gorunum, form);
        }

        TempData["Bildirim"] = id.HasValue ? "Çalışma aralığı güncellendi." : "Çalışma aralığı eklendi.";
        return RedirectToAction("Index", "Klinik");
    }
}
