using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

internal static class RandevuSorgulari
{
    internal static IQueryable<Randevu> GelecekAktifRandevular(this ApplicationDbContext veritabani, DateTime simdiUtc) =>
        veritabani.Randevular.Where(kayit => kayit.BaslangicUtc >= simdiUtc &&
            (kayit.Durum == RandevuDurumu.Bekliyor || kayit.Durum == RandevuDurumu.Onaylandi));
}
