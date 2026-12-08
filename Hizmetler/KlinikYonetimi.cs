using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

internal sealed class KlinikYonetimi(ApplicationDbContext veritabani, ILogger<KlinikYonetimi> gunluk) : IKlinikYonetimi
{
    internal const int KlinikId = 1;
    private static readonly TimeZoneInfo TurkiyeSaatDilimi = TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");

    private IQueryable<KlinikCalismaSaati> KlinikSaatleri =>
        veritabani.KlinikCalismaSaatleri.Where(saat => saat.KlinikId == KlinikId);

    public Task<Klinik?> GetirAsync(CancellationToken iptal) =>
        veritabani.Klinikler.AsNoTracking().SingleOrDefaultAsync(klinik => klinik.Id == KlinikId, iptal);

    public Task<IslemSonucu> AdGuncelleAsync(string ad, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            ad = ad.Trim();
            if (ad.Length is < 1 or > 100)
            {
                return new("Klinik adı 1 ile 100 karakter arasında olmalıdır.");
            }

            var klinik = await veritabani.Klinikler.FindAsync([KlinikId], iptal);
            if (klinik is null)
            {
                return new(KayitBulunamadi: true);
            }

            klinik.Ad = ad;
            return new();
        }, iptal);

    public async Task<IReadOnlyList<KlinikCalismaSaati>> SaatleriGetirAsync(CancellationToken iptal) =>
        await KlinikSaatleri.AsNoTracking().OrderBy(saat => saat.BaslangicDakika).ToListAsync(iptal);

    public Task<KlinikCalismaSaati?> SaatGetirAsync(int id, CancellationToken iptal) =>
        KlinikSaatleri.AsNoTracking().SingleOrDefaultAsync(saat => saat.Id == id, iptal);

    public Task<IslemSonucu> SaatKaydetAsync(int? id, DayOfWeek gun, int baslangic, int bitis, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            if (!Enum.IsDefined(gun) || baslangic < 0 || bitis > 1440 || baslangic >= bitis)
            {
                return new("Başlangıç saati bitiş saatinden önce olmalıdır.");
            }

            var saatler = await KlinikSaatleri.ToListAsync(iptal);
            var mevcut = saatler.Find(saat => saat.Id == id);
            if (id.HasValue && mevcut is null)
            {
                return new(KayitBulunamadi: true);
            }

            var digerSaatler = saatler.Where(saat => saat.Id != id).ToList();
            if (digerSaatler.Any(saat => saat.Gun == gun && saat.BaslangicDakika < bitis && saat.BitisDakika > baslangic))
            {
                return new("Bu çalışma aralığı aynı gündeki başka bir aralıkla çakışıyor.");
            }

            var onerilen = new KlinikCalismaSaati
            {
                KlinikId = KlinikId, Gun = gun, BaslangicDakika = baslangic, BitisDakika = bitis
            };
            if (mevcut is null)
            {
                veritabani.KlinikCalismaSaatleri.Add(onerilen);
                return new();
            }

            digerSaatler.Add(onerilen);
            var engel = await BagliKayitlariDenetleAsync(mevcut, digerSaatler, iptal);
            if (engel is not null)
            {
                return new(engel);
            }

            mevcut.Gun = gun;
            mevcut.BaslangicDakika = baslangic;
            mevcut.BitisDakika = bitis;
            return new();
        }, iptal);

    public Task<IslemSonucu> SaatSilAsync(int id, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            var saatler = await KlinikSaatleri.ToListAsync(iptal);
            var mevcut = saatler.Find(saat => saat.Id == id);
            if (mevcut is null)
            {
                return new(KayitBulunamadi: true);
            }

            saatler.Remove(mevcut);
            var engel = await BagliKayitlariDenetleAsync(mevcut, saatler, iptal);
            if (engel is not null)
            {
                return new(engel);
            }

            veritabani.KlinikCalismaSaatleri.Remove(mevcut);
            return new();
        }, iptal);

    private async Task<string?> BagliKayitlariDenetleAsync(
        KlinikCalismaSaati mevcut, List<KlinikCalismaSaati> sonrakiSaatler, CancellationToken iptal)
    {
        var ayniGun = sonrakiSaatler.Where(saat => saat.Gun == mevcut.Gun).ToList();
        if (ayniGun.Any(saat => Kapsiyor(saat, mevcut.BaslangicDakika, mevcut.BitisDakika)))
        {
            return null;
        }

        var simdiUtc = DateTime.UtcNow;
        var yerelSimdi = TimeZoneInfo.ConvertTimeFromUtc(simdiUtc, TurkiyeSaatDilimi);
        var bugun = DateOnly.FromDateTime(yerelSimdi);
        var bugunDakika = yerelSimdi.Hour * 60 + yerelSimdi.Minute;
        var musaitlikler = await veritabani.VeterinerMusaitlikleri
            .Where(kayit => kayit.Veteriner.KlinikId == KlinikId &&
                (kayit.Tarih > bugun || (kayit.Tarih == bugun && kayit.BitisDakika > bugunDakika)) &&
                kayit.BaslangicDakika >= mevcut.BaslangicDakika && kayit.BitisDakika <= mevcut.BitisDakika)
            .Select(kayit => new { kayit.Tarih, kayit.BaslangicDakika, kayit.BitisDakika })
            .ToListAsync(iptal);

        if (musaitlikler.Any(kayit => kayit.Tarih.DayOfWeek == mevcut.Gun &&
            !ayniGun.Any(saat => Kapsiyor(saat, kayit.BaslangicDakika, kayit.BitisDakika))))
        {
            return "Bu değişiklik gelecekteki bir veteriner müsaitliğini klinik çalışma saatlerinin dışında bırakıyor.";
        }

        var randevular = await veritabani.Randevular
            .Where(kayit => kayit.Veteriner.KlinikId == KlinikId && kayit.BaslangicUtc >= simdiUtc &&
                (kayit.Durum == RandevuDurumu.Bekliyor || kayit.Durum == RandevuDurumu.Onaylandi))
            .Select(kayit => new { kayit.BaslangicUtc, kayit.BitisUtc })
            .ToListAsync(iptal);

        foreach (var randevu in randevular)
        {
            var baslangic = TimeZoneInfo.ConvertTimeFromUtc(randevu.BaslangicUtc, TurkiyeSaatDilimi);
            if (baslangic.DayOfWeek != mevcut.Gun)
            {
                continue;
            }

            var bitis = TimeZoneInfo.ConvertTimeFromUtc(randevu.BitisUtc, TurkiyeSaatDilimi);
            var baslangicDakika = baslangic.TimeOfDay.TotalMinutes;
            var bitisDakika = (bitis - baslangic.Date).TotalMinutes;
            if (Kapsiyor(mevcut, baslangicDakika, bitisDakika) &&
                !ayniGun.Any(saat => Kapsiyor(saat, baslangicDakika, bitisDakika)))
            {
                return "Bu değişiklik gelecekteki bekleyen veya onaylanan bir randevuyu klinik çalışma saatlerinin dışında bırakıyor.";
            }
        }

        return null;
    }

    private static bool Kapsiyor(KlinikCalismaSaati saat, double baslangic, double bitis) =>
        saat.BaslangicDakika <= baslangic && saat.BitisDakika >= bitis;
}
