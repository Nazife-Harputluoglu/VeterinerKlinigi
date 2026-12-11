using Microsoft.AspNetCore.Authorization;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.Kimlik;

namespace VeterinerKlinigi.Controllers;

[Authorize(Policy = KullaniciRolleri.Uye)]
public sealed class RandevularimController(IRandevuYonetimi yonetim) : RandevuDuzenlemeEkrani(yonetim)
{
    protected override string Rol => KullaniciRolleri.Uye;
}
