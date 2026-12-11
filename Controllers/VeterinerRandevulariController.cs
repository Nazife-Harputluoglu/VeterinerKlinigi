using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.Kimlik;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Policy = KullaniciRolleri.Veteriner)]
public sealed class VeterinerRandevulariController(IRandevuYonetimi yonetim) : RandevuEkrani(yonetim)
{
    protected override string Rol => KullaniciRolleri.Veteriner;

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
