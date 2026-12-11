using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

internal sealed partial class RandevuYonetimi
{
    private const int SaatAdimi = 15;

    private sealed record Aralik(int Baslangic, int Bitis)
    {
        internal bool Kapsiyor(double baslangic, double bitis) => Baslangic <= baslangic && Bitis >= bitis;
    }

    private sealed record DoluAralik(DateTime BaslangicUtc, DateTime BitisUtc);

    private sealed record Uygunluk(int Sure, long Ucret, IReadOnlyList<Aralik> Klinik,
        IReadOnlyList<Aralik> Veteriner, IReadOnlyList<DoluAralik> Dolu, string? Hata = null)
    {
        internal string? Denetle(DateTime baslangic, DateTime bitis, DateTime simdi)
        {
            if (baslangic <= simdi) return "Randevu başlangıcı geçmişte olamaz.";
            var yerelBaslangic = RandevuZamani.YereleCevir(baslangic);
            var bitisDakika = (RandevuZamani.YereleCevir(bitis) - yerelBaslangic.Date).TotalMinutes;
            var baslangicDakika = yerelBaslangic.TimeOfDay.TotalMinutes;
            if (!Klinik.Any(aralik => aralik.Kapsiyor(baslangicDakika, bitisDakika)))
                return "Randevunun tamamı klinik çalışma saatlerinde olmalıdır.";
            if (!Veteriner.Any(aralik => aralik.Kapsiyor(baslangicDakika, bitisDakika)))
                return "Randevunun tamamı veterinerin müsaitlik aralığına sığmalıdır.";
            if (Dolu.Any(aralik => aralik.BaslangicUtc < bitis && aralik.BitisUtc > baslangic))
                return "Bu saat veterinerin veya evcil hayvanın başka bir aktif randevusuyla çakışıyor.";
            return null;
        }
    }

    public async Task<RandevuSaatleri?> SaatleriGetirAsync(
        ClaimsPrincipal kullanici, int? id, RandevuGirdisi girdi, CancellationToken iptal)
    {
        var yetki = YetkiyiAl(kullanici);
        if (yetki?.RezervasyonYapabilir != true) return null;

        var simdi = DateTime.UtcNow;
        Randevu? kayit = null;
        if (id.HasValue)
        {
            kayit = await Erisilebilir(yetki).AsNoTracking().SingleOrDefaultAsync(randevu => randevu.Id == id, iptal);
            if (kayit is null) return null;
            if (!Duzenlenebilir(kayit, simdi)) return new(0, 0, [], "Yalnızca gelecekteki bekleyen randevular düzenlenebilir.");
        }

        var uygunluk = await UygunluguGetirAsync(yetki, kayit, girdi, simdi, iptal);
        if (uygunluk.Hata is not null) return new(uygunluk.Sure, uygunluk.Ucret, [], uygunluk.Hata);

        var saatler = new List<int>();
        for (var dakika = 0; dakika + uygunluk.Sure <= 1440; dakika += SaatAdimi)
        {
            var baslangic = RandevuZamani.UtcyeCevir(girdi.Tarih, dakika);
            if (uygunluk.Denetle(baslangic, baslangic.AddMinutes(uygunluk.Sure), simdi) is null)
                saatler.Add(dakika);
        }
        return new(uygunluk.Sure, uygunluk.Ucret, saatler,
            saatler.Count == 0 ? "Bu tarih için uygun saat bulunamadı. Başka bir tarih veya veteriner seçin." : null);
    }

    private async Task<Uygunluk> UygunluguGetirAsync(
        Yetki yetki, Randevu? kayit, RandevuGirdisi girdi, DateTime simdi, CancellationToken iptal)
    {
        if (girdi.Tarih < DateOnly.FromDateTime(RandevuZamani.YereleCevir(simdi)) || girdi.Tarih == DateOnly.MaxValue)
            return new(0, 0, [], [], [], "Geçmiş veya geçersiz bir randevu tarihi seçilemez.");

        // Onay sırasında hayvan, yetki kapsamında bulunan randevudan gelir.
        if (!yetki.Veteriner && !await Hayvanlar(yetki).AnyAsync(hayvan => hayvan.Id == girdi.EvcilHayvanId, iptal))
            return new(0, 0, [], [], [], "Geçerli bir evcil hayvan seçin.");

        var hizmet = await Hizmetler.AsNoTracking().Where(h => h.Id == girdi.HizmetId && h.AktifMi)
            .Select(h => new { h.SureDakika, h.UcretKurus }).SingleOrDefaultAsync(iptal);
        if (hizmet is null) return new(0, 0, [], [], [], "Geçerli ve aktif bir hizmet seçin.");

        var snapshot = kayit is not null && kayit.HizmetId == girdi.HizmetId;
        var sure = snapshot ? kayit!.SureDakika : hizmet.SureDakika;
        var ucret = snapshot ? kayit!.UcretKurus : hizmet.UcretKurus;
        if (!await Veterinerler.AnyAsync(v => v.Id == girdi.VeterinerId && v.AktifMi &&
            v.VeterinerHizmetleri.Any(bag => bag.HizmetId == girdi.HizmetId), iptal))
            return new(sure, ucret, [], [], [], "Bu hizmeti verebilen aktif bir veteriner seçin.");

        var gun = girdi.Tarih.DayOfWeek;
        var klinik = await veritabani.KlinikCalismaSaatleri.AsNoTracking()
            .Where(saat => saat.KlinikId == KlinikYonetimi.KlinikId && saat.Gun == gun)
            .Select(saat => new Aralik(saat.BaslangicDakika, saat.BitisDakika)).ToListAsync(iptal);
        var veteriner = await veritabani.VeterinerMusaitlikleri.AsNoTracking()
            .Where(saat => saat.VeterinerId == girdi.VeterinerId && saat.Tarih == girdi.Tarih)
            .Select(saat => new Aralik(saat.BaslangicDakika, saat.BitisDakika)).ToListAsync(iptal);
        var gunBaslangici = RandevuZamani.UtcyeCevir(girdi.Tarih);
        var gunBitisi = RandevuZamani.UtcyeCevir(girdi.Tarih, 1440);
        var kayitId = kayit?.Id;
        var dolu = await veritabani.AktifRandevular().AsNoTracking()
            .Where(r => r.Id != kayitId && (r.VeterinerId == girdi.VeterinerId || r.EvcilHayvanId == girdi.EvcilHayvanId) &&
                r.BaslangicUtc < gunBitisi && r.BitisUtc > gunBaslangici)
            .Select(r => new DoluAralik(r.BaslangicUtc, r.BitisUtc)).ToListAsync(iptal);

        return new(sure, ucret, klinik, veteriner, dolu);
    }
}
