using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[AutoValidateAntiforgeryToken]
public sealed class AsiKayitlariController(IAsiKaydiYonetimi yonetim) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AsiFiltreForm filtre, CancellationToken iptal)
    {
        var sorgu = filtre.Donustur();
        if (sorgu is null)
        {
            ModelState.AddModelError(string.Empty, "Geçerli bir tarih aralığı girin.");
        }

        var kayitlar = ModelState.IsValid && sorgu is not null
            ? await yonetim.AdminListeleAsync(sorgu, iptal) : [];
        return View(new AsiListesiViewModel(filtre, kayitlar,
            await yonetim.AdminHayvanlariGetirAsync(iptal), EvcilHayvanYonetimi.Bugun));
    }

    [HttpGet]
    public Task<IActionResult> Create(CancellationToken iptal) => FormuGosterAsync(nameof(Create), new(), iptal);

    [HttpPost]
    public Task<IActionResult> Create(AsiKaydiForm form, CancellationToken iptal) =>
        KaydetAsync(null, form, nameof(Create), iptal);

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id, CancellationToken iptal)
    {
        var kayit = await yonetim.AdminGetirAsync(id, iptal);
        return kayit is null ? NotFound() : View(new AsiDetayViewModel(kayit, EvcilHayvanYonetimi.Bugun));
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id, CancellationToken iptal)
    {
        var kayit = await yonetim.AdminGetirAsync(id, iptal);
        return kayit is null ? NotFound() : await FormuGosterAsync(nameof(Edit), AsiKaydiForm.Kayittan(kayit), iptal);
    }

    [HttpPost]
    public Task<IActionResult> Edit([FromRoute] int id, AsiKaydiForm form, CancellationToken iptal) =>
        KaydetAsync(id, form, nameof(Edit), iptal);

    [HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken iptal)
    {
        var kayit = await yonetim.AdminGetirAsync(id, iptal);
        return kayit is null ? NotFound() : View(new AsiDetayViewModel(kayit, EvcilHayvanYonetimi.Bugun));
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> SilOnayla([FromRoute] int id, CancellationToken iptal)
    {
        var sonuc = await yonetim.SilAsync(id, iptal);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }
        if (sonuc.Hata is not null)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata);
            return await Delete(id, iptal);
        }

        TempData["Bildirim"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> KaydetAsync(int? id, AsiKaydiForm form, string gorunum, CancellationToken iptal)
    {
        if (ModelState.IsValid)
        {
            var uygulama = AsiTarihleri.Oku(form.UygulamaTarihi);
            var sonraki = AsiTarihleri.Oku(form.SonrakiDozTarihi);
            if (uygulama is null)
            {
                ModelState.AddModelError(nameof(form.UygulamaTarihi), "Geçerli bir uygulama tarihi girin.");
            }
            if (sonraki is null)
            {
                ModelState.AddModelError(nameof(form.SonrakiDozTarihi), "Geçerli bir sonraki doz tarihi girin.");
            }

            if (uygulama is DateOnly ilk && sonraki is DateOnly son)
            {
                var sonuc = await yonetim.KaydetAsync(id, new(form.EvcilHayvanId!.Value, form.AsiAdi, ilk, son), iptal);
                if (sonuc.KayitBulunamadi)
                {
                    return NotFound();
                }
                if (sonuc.Hata is null)
                {
                    TempData["Bildirim"] = id.HasValue ? "Aşı kaydı güncellendi." : "Aşı kaydı eklendi.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, sonuc.Hata);
            }
        }

        if (id is int kayitId && await yonetim.AdminGetirAsync(kayitId, iptal) is null)
        {
            return NotFound();
        }
        return await FormuGosterAsync(gorunum, form, iptal);
    }

    private async Task<IActionResult> FormuGosterAsync(string gorunum, AsiKaydiForm form, CancellationToken iptal)
    {
        ViewBag.Hayvanlar = (await yonetim.AdminHayvanlariGetirAsync(iptal))
            .Select(hayvan => new SelectListItem($"{hayvan.Ad} — {hayvan.Sahip} (#{hayvan.Id})", hayvan.Id.ToString()))
            .ToList();
        return View(gorunum, form);
    }
}
