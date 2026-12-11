using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

internal static class RandevuSorgulari
{
    internal static IQueryable<Randevu> AktifRandevular(this ApplicationDbContext veritabani) =>
        veritabani.Randevular.Where(kayit => kayit.Durum == RandevuDurumu.Bekliyor || kayit.Durum == RandevuDurumu.Onaylandi);

    internal static IQueryable<Randevu> GelecekAktifRandevular(this ApplicationDbContext veritabani, DateTime simdiUtc) =>
        veritabani.AktifRandevular().Where(kayit => kayit.BaslangicUtc >= simdiUtc);
}
