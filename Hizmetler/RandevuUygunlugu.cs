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
        IReadOnlyList<Aralik> Veteriner, IReadOnlyList<DoluAralik> Dolu, IslemSonucu? Hata = null)
    {
        internal (string? Hayvan, string Veteriner, string Hizmet) Adlar { get; init; }

        internal IslemSonucu? Denetle(DateTime baslangic, DateTime bitis, DateTime simdi)
        {
            if (baslangic <= simdi) return new("Randevu başlangıcı geçmişte olamaz.");
            var yerelBaslangic = RandevuZamani.YereleCevir(baslangic);
            var bitisDakika = (RandevuZamani.YereleCevir(bitis) - yerelBaslangic.Date).TotalMinutes;
            var baslangicDakika = yerelBaslangic.TimeOfDay.TotalMinutes;
            if (!Klinik.Any(aralik => aralik.Kapsiyor(baslangicDakika, bitisDakika)))
                return new("Randevunun tamamı klinik çalışma saatlerinde olmalıdır.") { HataTuru = IslemHataTuru.Cakisma };
            if (!Veteriner.Any(aralik => aralik.Kapsiyor(baslangicDakika, bitisDakika)))
                return new("Randevunun tamamı veterinerin müsaitlik aralığına sığmalıdır.") { HataTuru = IslemHataTuru.Cakisma };
            if (Dolu.Any(aralik => aralik.BaslangicUtc < bitis && aralik.BitisUtc > baslangic))
                return new("Bu saat veterinerin veya evcil hayvanın başka bir aktif randevusuyla çakışıyor.")
                { HataTuru = IslemHataTuru.Cakisma };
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

        var uygunluk = await UygunluguGetirAsync(yetki, kayit, girdi.EvcilHayvanId,
            girdi.HizmetId, girdi.VeterinerId, girdi.Tarih, simdi, iptal);
        if (uygunluk.Hata is not null)
            return new(uygunluk.Sure, uygunluk.Ucret, [], uygunluk.Hata.Hata) { Hata = uygunluk.Hata };

        var saatler = SaatleriHesapla(uygunluk, girdi.Tarih, simdi);
        return new(uygunluk.Sure, uygunluk.Ucret, saatler,
            saatler.Count == 0 ? "Bu tarih için uygun saat bulunamadı. Başka bir tarih veya veteriner seçin." : null);
    }

    public async Task<RandevuGenelUygunluk> HizmetSaatleriniGetirAsync(
        ClaimsPrincipal kullanici, int hizmetId, DateOnly tarih, int? hayvanId, CancellationToken iptal)
    {
        var yetki = YetkiyiAl(kullanici);
        if (yetki?.RezervasyonYapabilir != true ||
            (hayvanId.HasValue && !await Hayvanlar(yetki).AnyAsync(h => h.Id == hayvanId.Value, iptal)))
        {
            return new(null, [], new("Evcil hayvan bulunamadı veya erişilemiyor.") { HataTuru = IslemHataTuru.Bulunamadi });
        }

        var simdi = DateTime.UtcNow;
        var tarihHatasi = TarihiDogrula(tarih, simdi);
        if (tarihHatasi is not null) return new(null, [], tarihHatasi);

        var hizmet = await Hizmetler.AsNoTracking().Where(h => h.Id == hizmetId && h.AktifMi)
            .Select(h => new RandevuHizmetSecenegi(h.Id, h.Ad, h.SureDakika, h.UcretKurus))
            .SingleOrDefaultAsync(iptal);
        if (hizmet is null) return new(null, [], new("Geçerli ve aktif bir hizmet seçin."));

        var veterinerler = await VeterinerleriGetirAsync(kullanici, hizmetId, iptal);
        var sonuc = new List<VeterinerSaatleri>();
        foreach (var veteriner in veterinerler)
        {
            var uygunluk = await UygunluguGetirAsync(yetki, null, hayvanId,
                hizmetId, veteriner.Id, tarih, simdi, iptal);
            if (uygunluk.Hata?.HataTuru == IslemHataTuru.Bulunamadi)
                return new(null, [], uygunluk.Hata);
            if (uygunluk.Hata is not null) continue;
            var saatler = SaatleriHesapla(uygunluk, tarih, simdi);
            if (saatler.Count > 0)
                sonuc.Add(new(veteriner.Id, veteriner.Ad, saatler));
        }

        return new(hizmet, sonuc);
    }

    private static List<int> SaatleriHesapla(Uygunluk uygunluk, DateOnly tarih, DateTime simdi)
    {
        var saatler = new List<int>();
        for (var dakika = 0; dakika + uygunluk.Sure <= 1440; dakika += SaatAdimi)
        {
            var baslangic = RandevuZamani.UtcyeCevir(tarih, dakika);
            if (uygunluk.Denetle(baslangic, baslangic.AddMinutes(uygunluk.Sure), simdi) is null)
                saatler.Add(dakika);
        }
        return saatler;
    }

    private static IslemSonucu? TarihiDogrula(DateOnly tarih, DateTime simdi) =>
        tarih < DateOnly.FromDateTime(RandevuZamani.YereleCevir(simdi)) || tarih == DateOnly.MaxValue
            ? new("Geçmiş veya geçersiz bir randevu tarihi seçilemez.") : null;

    private async Task<Uygunluk> UygunluguGetirAsync(
        Yetki yetki, Randevu? kayit, int? hayvanId, int hizmetId, int veterinerId,
        DateOnly tarih, DateTime simdi, CancellationToken iptal)
    {
        var tarihHatasi = TarihiDogrula(tarih, simdi);
        if (tarihHatasi is not null)
            return new(0, 0, [], [], [], tarihHatasi);

        // Onay sırasında hayvan, yetki kapsamında bulunan randevudan gelir.
        string? hayvanAdi = null;
        if (!yetki.Veteriner && hayvanId is int evcilHayvanId)
        {
            hayvanAdi = await Hayvanlar(yetki).Where(hayvan => hayvan.Id == evcilHayvanId)
                .Select(hayvan => hayvan.Ad).SingleOrDefaultAsync(iptal);
            if (hayvanAdi is null)
                return new(0, 0, [], [], [], new("Geçerli bir evcil hayvan seçin.") { HataTuru = IslemHataTuru.Bulunamadi });
        }

        var hizmet = await Hizmetler.AsNoTracking().Where(h => h.Id == hizmetId)
            .Select(h => new { h.Ad, h.SureDakika, h.UcretKurus, h.AktifMi }).SingleOrDefaultAsync(iptal);
        if (hizmet is null) return new(0, 0, [], [], [], new("Geçerli ve aktif bir hizmet seçin."));
        if (!hizmet.AktifMi)
            return new(0, 0, [], [], [], new("Geçerli ve aktif bir hizmet seçin.") { HataTuru = IslemHataTuru.Cakisma });

        var snapshot = kayit is not null && kayit.HizmetId == hizmetId;
        var sure = snapshot ? kayit!.SureDakika : hizmet.SureDakika;
        var ucret = snapshot ? kayit!.UcretKurus : hizmet.UcretKurus;
        var hekim = await Veterinerler.AsNoTracking().Where(v => v.Id == veterinerId)
            .Select(v => new { v.AdSoyad, v.AktifMi, HizmetiVeriyor = v.VeterinerHizmetleri.Any(bag => bag.HizmetId == hizmetId) })
            .SingleOrDefaultAsync(iptal);
        if (hekim is null)
            return new(sure, ucret, [], [], [], new("Bu hizmeti verebilen aktif bir veteriner seçin."));
        if (!hekim.AktifMi || !hekim.HizmetiVeriyor)
            return new(sure, ucret, [], [], [], new("Bu hizmeti verebilen aktif bir veteriner seçin.")
                { HataTuru = IslemHataTuru.Cakisma });

        var gun = tarih.DayOfWeek;
        var klinik = await veritabani.KlinikCalismaSaatleri.AsNoTracking()
            .Where(saat => saat.KlinikId == KlinikYonetimi.KlinikId && saat.Gun == gun)
            .Select(saat => new Aralik(saat.BaslangicDakika, saat.BitisDakika)).ToListAsync(iptal);
        var veteriner = await veritabani.VeterinerMusaitlikleri.AsNoTracking()
            .Where(saat => saat.VeterinerId == veterinerId && saat.Tarih == tarih)
            .Select(saat => new Aralik(saat.BaslangicDakika, saat.BitisDakika)).ToListAsync(iptal);
        var gunBaslangici = RandevuZamani.UtcyeCevir(tarih);
        var gunBitisi = RandevuZamani.UtcyeCevir(tarih, 1440);
        var kayitId = kayit?.Id;
        var dolu = await veritabani.AktifRandevular().AsNoTracking()
            .Where(r => r.Id != kayitId && (r.VeterinerId == veterinerId || r.EvcilHayvanId == hayvanId) &&
                r.BaslangicUtc < gunBitisi && r.BitisUtc > gunBaslangici)
            .Select(r => new DoluAralik(r.BaslangicUtc, r.BitisUtc)).ToListAsync(iptal);

        return new(sure, ucret, klinik, veteriner, dolu) { Adlar = (hayvanAdi, hekim.AdSoyad, hizmet.Ad) };
    }
}
