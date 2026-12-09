using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Hizmetler;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[AutoValidateAntiforgeryToken]
public sealed class VeterinerlerController(
    IVeterinerYonetimi yonetim, IUzmanlikYonetimi uzmanliklar, IHizmetYonetimi hizmetler) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? ad, int? uzmanlik, int? hizmet, bool? aktif, CancellationToken iptal) =>
        View(new VeterinerListesiViewModel(await yonetim.ListeleAsync(ad, uzmanlik, hizmet, aktif, iptal),
            await uzmanliklar.ListeleAsync(iptal), await hizmetler.ListeleAsync(null, null, iptal), ad, uzmanlik, hizmet, aktif));

    [HttpGet]
    public Task<IActionResult> Create(CancellationToken iptal) => FormuGosterAsync(nameof(Create), new VeterinerEklemeForm(), null, iptal);

    [HttpPost]
    public Task<IActionResult> Create(VeterinerEklemeForm form, CancellationToken iptal) =>
        KaydetAsync(null, form, form.Parola, nameof(Create), iptal);

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken iptal)
    {
        var kayit = await yonetim.GetirAsync(id, iptal);
        return kayit is null ? NotFound() : await FormuGosterAsync(nameof(Edit), VeterinerForm.Kayittan(kayit), id, iptal);
    }

    [HttpPost]
    public Task<IActionResult> Edit(int id, VeterinerForm form, CancellationToken iptal) =>
        KaydetAsync(id, form, null, nameof(Edit), iptal);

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

        TempData["Bildirim"] = "Veteriner ve kullanıcı hesabı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> KaydetAsync(int? id, VeterinerForm form, string? parola, string gorunum, CancellationToken iptal)
    {
        if (ModelState.IsValid)
        {
            var bilgiler = new VeterinerBilgileri(form.AdSoyad, form.Eposta, parola, form.AktifMi, form.UzmanlikIds, form.HizmetIds);
            var sonuc = await yonetim.KaydetAsync(id, bilgiler, iptal);
            if (sonuc.KayitBulunamadi) return NotFound();
            if (sonuc.Hata is null)
            {
                TempData["Bildirim"] = id.HasValue ? "Veteriner güncellendi." : "Veteriner ve kullanıcı hesabı oluşturuldu.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata);
        }

        return await FormuGosterAsync(gorunum, form, id, iptal);
    }

    private async Task<IActionResult> FormuGosterAsync(string gorunum, VeterinerForm form, int? id, CancellationToken iptal)
    {
        int[] atanmisHizmetler = [];
        if (id is int veterinerId)
        {
            var kayit = await yonetim.GetirAsync(veterinerId, iptal);
            if (kayit is null) return NotFound();
            atanmisHizmetler = kayit.VeterinerHizmetleri.Select(bag => bag.HizmetId).ToArray();
        }

        ViewBag.Uzmanliklar = (await uzmanliklar.ListeleAsync(iptal))
            .Select(kayit => new SelectListItem(kayit.Ad, kayit.Id.ToString())).ToList();
        ViewBag.Hizmetler = (await hizmetler.ListeleAsync(null, null, iptal))
            .Where(kayit => kayit.AktifMi || atanmisHizmetler.Contains(kayit.Id))
            .Select(kayit => new SelectListItem(kayit.Ad + (kayit.AktifMi ? "" : " (Pasif)"), kayit.Id.ToString())).ToList();
        return View(gorunum, form);
    }
}
