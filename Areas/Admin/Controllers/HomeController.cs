using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Kimlik;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
public sealed class HomeController(
    ApplicationDbContext veritabani,
    UserManager<IdentityUser> kullaniciYoneticisi) : Controller
{
    private static readonly TimeZoneInfo TurkiyeSaatDilimi =
        TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var veterinerler = await veritabani.Veterinerler
            .GroupBy(veteriner => veteriner.AktifMi)
            .Select(grup => new { AktifMi = grup.Key, Sayi = grup.Count() })
            .ToDictionaryAsync(grup => grup.AktifMi, grup => grup.Sayi, cancellationToken);

        var hizmetler = await veritabani.Hizmetler
            .GroupBy(hizmet => hizmet.AktifMi)
            .Select(grup => new { AktifMi = grup.Key, Sayi = grup.Count() })
            .ToDictionaryAsync(grup => grup.AktifMi, grup => grup.Sayi, cancellationToken);

        var randevular = await veritabani.Randevular
            .GroupBy(randevu => randevu.Durum)
            .Select(grup => new { Durum = grup.Key, Sayi = grup.Count() })
            .ToDictionaryAsync(grup => grup.Durum, grup => grup.Sayi, cancellationToken);

        var uyeRolAdi = kullaniciYoneticisi.NormalizeName(KullaniciRolleri.Uye);
        var uyeSayisi = await (
            from kullanici in kullaniciYoneticisi.Users
            join kullaniciRolu in veritabani.UserRoles on kullanici.Id equals kullaniciRolu.UserId
            join rol in veritabani.Roles on kullaniciRolu.RoleId equals rol.Id
            where rol.NormalizedName == uyeRolAdi
            select kullanici.Id
        ).CountAsync(cancellationToken);
        var hayvanSayisi = await veritabani.EvcilHayvanlar.CountAsync(cancellationToken);

        var sonRandevular = await veritabani.Randevular.AsNoTracking()
            .OrderByDescending(randevu => randevu.BaslangicUtc)
            .ThenByDescending(randevu => randevu.Id)
            .Take(5)
            .Select(randevu => new
            {
                HayvanAdi = randevu.EvcilHayvan.Ad,
                VeterinerAdi = randevu.Veteriner.AdSoyad,
                HizmetAdi = randevu.Hizmet.Ad,
                randevu.BaslangicUtc,
                randevu.Durum
            })
            .ToListAsync(cancellationToken);

        return View(new GenelBakisViewModel
        {
            ToplamVeteriner = veterinerler.Values.Sum(),
            AktifVeteriner = veterinerler.GetValueOrDefault(true),
            ToplamHizmet = hizmetler.Values.Sum(),
            AktifHizmet = hizmetler.GetValueOrDefault(true),
            ToplamUye = uyeSayisi,
            ToplamEvcilHayvan = hayvanSayisi,
            ToplamRandevu = randevular.Values.Sum(),
            BekleyenRandevu = randevular.GetValueOrDefault(RandevuDurumu.Bekliyor),
            OnaylananRandevu = randevular.GetValueOrDefault(RandevuDurumu.Onaylandi),
            TamamlananRandevu = randevular.GetValueOrDefault(RandevuDurumu.Tamamlandi),
            SonRandevular = sonRandevular.Select(randevu => new RandevuOzetiViewModel(
                randevu.HayvanAdi,
                randevu.VeterinerAdi,
                randevu.HizmetAdi,
                TimeZoneInfo.ConvertTimeFromUtc(randevu.BaslangicUtc, TurkiyeSaatDilimi),
                randevu.Durum)).ToList()
        });
    }
}
