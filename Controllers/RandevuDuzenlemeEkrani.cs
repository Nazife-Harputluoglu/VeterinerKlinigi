using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

public abstract class RandevuDuzenlemeEkrani(IRandevuYonetimi yonetim) : RandevuEkrani(yonetim)
{
    [HttpGet]
    public Task<IActionResult> Create(int? evcilHayvanId, CancellationToken iptal) =>
        FormuGosterAsync(new RandevuForm { EvcilHayvanId = evcilHayvanId }, null, iptal);

    [HttpPost]
    public Task<IActionResult> Create(RandevuForm form, CancellationToken iptal) =>
        KaydetAsync(null, form, iptal);

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id, CancellationToken iptal)
    {
        var kayit = await Yonetim.GetirAsync(User, id, iptal);
        if (kayit is null) return NotFound();
        if (kayit.Durum != RandevuDurumu.Bekliyor || kayit.BaslangicUtc <= DateTime.UtcNow)
        {
            ModelState.AddModelError(string.Empty, "Yalnızca gelecekteki bekleyen randevular düzenlenebilir.");
            return await Details(id, iptal);
        }
        return await FormuGosterAsync(RandevuForm.Kayittan(kayit), id, iptal);
    }

    [HttpPost]
    public Task<IActionResult> Edit([FromRoute] int id, RandevuForm form, CancellationToken iptal) =>
        KaydetAsync(id, form, iptal);

    [HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken iptal)
    {
        var kayit = await Yonetim.GetirAsync(User, id, iptal);
        if (kayit is null) return NotFound();
        if (kayit.Durum != RandevuDurumu.Bekliyor || kayit.BaslangicUtc <= DateTime.UtcNow)
        {
            ModelState.AddModelError(string.Empty, "Yalnızca gelecekteki bekleyen randevular silinebilir.");
            return await Details(id, iptal);
        }
        return View(Gorunumler + "Delete.cshtml", new RandevuDetayViewModel(kayit, Rol, DateTime.UtcNow));
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> SilOnayla([FromRoute] int id, CancellationToken iptal)
    {
        var sonuc = await Yonetim.SilAsync(User, id, iptal);
        if (sonuc.KayitBulunamadi) return NotFound();
        if (sonuc.Hata is not null)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata);
            return await Delete(id, iptal);
        }
        TempData["Bildirim"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> UygunVeterinerler(int hizmetId, CancellationToken iptal) =>
        Json(await Yonetim.VeterinerleriGetirAsync(User, hizmetId, iptal));

    [HttpGet]
    public async Task<IActionResult> UygunSaatler(
        int? randevuId, int evcilHayvanId, int hizmetId, int veterinerId, string? tarih, CancellationToken iptal)
    {
        var gun = RandevuGorunumu.TarihOku(tarih);
        if (!ModelState.IsValid || gun is null) return BadRequest();
        var sonuc = await Yonetim.SaatleriGetirAsync(User, randevuId,
            new(evcilHayvanId, hizmetId, veterinerId, gun.Value, 0), iptal);
        if (sonuc is null) return NotFound();
        return Json(new
        {
            sonuc.SureDakika,
            Ucret = RandevuGorunumu.Ucret(sonuc.UcretKurus),
            Saatler = sonuc.Dakikalar.Select(dakika => new { Dakika = dakika, Saat = RandevuGorunumu.Saat(dakika) }),
            sonuc.Mesaj
        });
    }

    private async Task<IActionResult> KaydetAsync(int? id, RandevuForm form, CancellationToken iptal)
    {
        if (ModelState.IsValid)
        {
            var tarih = RandevuGorunumu.TarihOku(form.Tarih);
            if (tarih is null)
            {
                ModelState.AddModelError(nameof(form.Tarih), "Geçerli bir randevu tarihi girin.");
            }
            else
            {
                var kaydetme = await Yonetim.KaydetAsync(User, id, new(form.EvcilHayvanId!.Value,
                    form.HizmetId!.Value, form.VeterinerId!.Value, tarih.Value, form.BaslangicDakika!.Value), iptal);
                var sonuc = kaydetme.Islem;
                if (sonuc.KayitBulunamadi) return NotFound();
                if (sonuc.Hata is null)
                {
                    TempData["Bildirim"] = id.HasValue ? "Randevu güncellendi." : "Randevu oluşturuldu.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, sonuc.Hata);
            }
        }
        if (id.HasValue && await Yonetim.GetirAsync(User, id.Value, iptal) is null) return NotFound();
        return await FormuGosterAsync(form, id, iptal);
    }

    private async Task<IActionResult> FormuGosterAsync(RandevuForm form, int? id, CancellationToken iptal)
    {
        ViewBag.Baslik = id.HasValue ? "Randevuyu Düzenle" : "Randevu Oluştur";
        ViewBag.RandevuId = id;
        ViewBag.Secenekler = await Yonetim.SecenekleriGetirAsync(User, true, iptal);
        return View(Gorunumler + "Form.cshtml", form);
    }
}
