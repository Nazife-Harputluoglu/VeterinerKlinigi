using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.Kimlik;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Policy = KullaniciRolleri.Veteriner)]
public sealed class VeterinerRandevulariController(
    IRandevuYonetimi yonetim, ApplicationDbContext veritabani, UserManager<IdentityUser> hesaplar) : RandevuEkrani(yonetim)
{
    protected override string Rol => KullaniciRolleri.Veteriner;

    [HttpGet]
    public async Task<IActionResult> GenelBakis(CancellationToken iptal) =>
        View(await Yonetim.VeterinerOzetiniGetirAsync(User, iptal));

    [HttpGet]
    public async Task<IActionResult> Muayeneler(CancellationToken iptal) =>
        View(await Yonetim.ListeleAsync(User, new(null, null, null, RandevuDurumu.Tamamlandi, null, null), iptal));

    [HttpGet]
    public async Task<IActionResult> Profil(CancellationToken iptal)
    {
        var kullaniciId = hesaplar.GetUserId(User);
        var profil = await veritabani.Veterinerler.AsNoTracking()
            .Where(kayit => kayit.KullaniciId == kullaniciId && kayit.AktifMi && kayit.KlinikId == KlinikYonetimi.KlinikId)
            .Select(kayit => new VeterinerPanelProfili(kayit.AdSoyad, kayit.Kullanici.Email, kayit.Klinik.Ad,
                kayit.VeterinerUzmanliklari.OrderBy(bag => bag.Uzmanlik.Ad).Select(bag => bag.Uzmanlik.Ad).ToList(),
                kayit.VeterinerHizmetleri.OrderBy(bag => bag.Hizmet.Ad).Select(bag => bag.Hizmet.Ad).ToList()))
            .SingleOrDefaultAsync(iptal);
        return profil is null ? NotFound() : View(profil);
    }

    [HttpPost]
    public Task<IActionResult> Onayla([FromRoute] int id, CancellationToken iptal) =>
        KararVerAsync(id, RandevuDurumu.Onaylandi, iptal);

    [HttpPost]
    public Task<IActionResult> Reddet([FromRoute] int id, CancellationToken iptal) =>
        KararVerAsync(id, RandevuDurumu.Reddedildi, iptal);

    [HttpPost]
    public async Task<IActionResult> Tamamla([FromRoute] int id, MuayeneNotuForm form, CancellationToken iptal)
    {
        if (!ModelState.IsValid) return await Details(id, iptal);
        var sonuc = await Yonetim.DurumuDegistirAsync(User, id, RandevuDurumu.Tamamlandi, form.MuayeneNotu, iptal);
        return await SonucuGosterAsync(id, sonuc, "Randevu tamamlandı.", iptal);
    }

    [HttpPost]
    public async Task<IActionResult> MuayeneNotuKaydet([FromRoute] int id, MuayeneNotuForm form, CancellationToken iptal)
    {
        if (!ModelState.IsValid) return await Details(id, iptal);
        var sonuc = await Yonetim.MuayeneNotunuKaydetAsync(User, id, form.MuayeneNotu, iptal);
        return await SonucuGosterAsync(id, sonuc, "Muayene notu güncellendi.", iptal);
    }
}
