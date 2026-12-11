using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Controllers;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.Kimlik;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
public sealed class RandevularController(IRandevuYonetimi yonetim) : RandevuDuzenlemeEkrani(yonetim)
{
    protected override string Rol => KullaniciRolleri.Admin;

    [HttpPost]
    public Task<IActionResult> Onayla([FromRoute] int id, CancellationToken iptal) =>
        KararVerAsync(id, RandevuDurumu.Onaylandi, iptal);

    [HttpPost]
    public Task<IActionResult> Reddet([FromRoute] int id, CancellationToken iptal) =>
        KararVerAsync(id, RandevuDurumu.Reddedildi, iptal);
}
