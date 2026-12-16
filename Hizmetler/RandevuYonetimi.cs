using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Kimlik;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

internal sealed partial class RandevuYonetimi(
    ApplicationDbContext veritabani, UserManager<IdentityUser> hesaplar, ILogger<RandevuYonetimi> gunluk)
    : IRandevuYonetimi
{
    private sealed record Yetki(string KullaniciId, string Rol)
    {
        internal bool Admin => Rol == KullaniciRolleri.Admin;
        internal bool Veteriner => Rol == KullaniciRolleri.Veteriner;
        internal bool RezervasyonYapabilir => Admin || Rol == KullaniciRolleri.Uye;
    }

    private Yetki? YetkiyiAl(ClaimsPrincipal kullanici)
    {
        var id = hesaplar.GetUserId(kullanici);
        if (kullanici.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(id))
        {
            return null;
        }
        foreach (var rol in new[] { KullaniciRolleri.Admin, KullaniciRolleri.Veteriner, KullaniciRolleri.Uye })
        {
            if (kullanici.IsInRole(rol))
            {
                return new(id, rol);
            }
        }
        return null;
    }

    private IQueryable<Randevu> Erisilebilir(Yetki yetki)
    {
        var sorgu = veritabani.Randevular.Where(kayit => kayit.Veteriner.KlinikId == KlinikYonetimi.KlinikId);
        if (yetki.Admin)
        {
            return sorgu;
        }
        return yetki.Veteriner
            ? sorgu.Where(kayit => kayit.Veteriner.KullaniciId == yetki.KullaniciId && kayit.Veteriner.AktifMi)
            : sorgu.Where(kayit => kayit.EvcilHayvan.SahipKullaniciId == yetki.KullaniciId);
    }

    private IQueryable<EvcilHayvan> Hayvanlar(Yetki yetki) => yetki.Admin
        ? veritabani.EvcilHayvanlar
        : veritabani.EvcilHayvanlar.Where(hayvan => hayvan.SahipKullaniciId == yetki.KullaniciId);

    private IQueryable<Hizmet> Hizmetler =>
        veritabani.Hizmetler.Where(kayit => kayit.KlinikId == KlinikYonetimi.KlinikId);

    private IQueryable<Veteriner> Veterinerler =>
        veritabani.Veterinerler.Where(kayit => kayit.KlinikId == KlinikYonetimi.KlinikId);

    private static IQueryable<RandevuBilgisi> Bilgiler(IQueryable<Randevu> sorgu, bool sahipGoster) =>
        sorgu.Select(kayit => new RandevuBilgisi(kayit.Id, kayit.EvcilHayvanId, kayit.EvcilHayvan.Ad,
            kayit.EvcilHayvan.Tur, kayit.EvcilHayvan.Irk,
            sahipGoster ? kayit.EvcilHayvan.SahipKullanici.Email ?? kayit.EvcilHayvan.SahipKullanici.UserName : null,
            kayit.VeterinerId, kayit.Veteriner.AdSoyad, kayit.HizmetId, kayit.Hizmet.Ad, kayit.BaslangicUtc,
            kayit.BitisUtc, kayit.SureDakika, kayit.UcretKurus, kayit.Durum,
            kayit.Durum == RandevuDurumu.Tamamlandi ? kayit.MuayeneNotu : null));

    public async Task<IReadOnlyList<RandevuBilgisi>> ListeleAsync(
        ClaimsPrincipal kullanici, RandevuFiltresi filtre, CancellationToken iptal)
    {
        var yetki = YetkiyiAl(kullanici);
        if (yetki is null) return [];

        var sorgu = Erisilebilir(yetki).AsNoTracking();
        if (filtre.EvcilHayvanId is int hayvan)
            sorgu = sorgu.Where(kayit => kayit.EvcilHayvanId == hayvan);
        if (filtre.HizmetId is int hizmet)
            sorgu = sorgu.Where(kayit => kayit.HizmetId == hizmet);
        if (filtre.VeterinerId is int veteriner)
            sorgu = sorgu.Where(kayit => kayit.VeterinerId == veteriner);
        if (filtre.Durum is RandevuDurumu durum)
            sorgu = sorgu.Where(kayit => kayit.Durum == durum);
        if (filtre.IlkTarih is DateOnly ilk)
        {
            var baslangic = RandevuZamani.UtcyeCevir(ilk);
            sorgu = sorgu.Where(kayit => kayit.BaslangicUtc >= baslangic);
        }
        if (filtre.SonTarih is DateOnly son && son < DateOnly.MaxValue)
        {
            var bitis = RandevuZamani.UtcyeCevir(son.AddDays(1));
            sorgu = sorgu.Where(kayit => kayit.BaslangicUtc < bitis);
        }

        return await Bilgiler(sorgu.OrderByDescending(kayit => kayit.BaslangicUtc)
            .ThenByDescending(kayit => kayit.Id), yetki.Admin || yetki.Veteriner).ToListAsync(iptal);
    }

    public async Task<VeterinerRandevuOzeti> VeterinerOzetiniGetirAsync(ClaimsPrincipal kullanici, CancellationToken iptal)
    {
        var yetki = YetkiyiAl(kullanici);
        if (yetki is not { Veteriner: true }) return new(0, 0, 0, 0);

        var bugun = DateOnly.FromDateTime(RandevuZamani.YereleCevir(DateTime.UtcNow));
        var baslangic = RandevuZamani.UtcyeCevir(bugun);
        var bitis = RandevuZamani.UtcyeCevir(bugun.AddDays(1));
        return await Erisilebilir(yetki).GroupBy(_ => 1)
            .Select(kayitlar => new VeterinerRandevuOzeti(
                kayitlar.Count(kayit => kayit.BaslangicUtc >= baslangic && kayit.BaslangicUtc < bitis),
                kayitlar.Count(kayit => kayit.Durum == RandevuDurumu.Bekliyor),
                kayitlar.Count(kayit => kayit.Durum == RandevuDurumu.Onaylandi),
                kayitlar.Count(kayit => kayit.Durum == RandevuDurumu.Tamamlandi)))
            .SingleOrDefaultAsync(iptal) ?? new(0, 0, 0, 0);
    }

    public async Task<RandevuBilgisi?> GetirAsync(ClaimsPrincipal kullanici, int id, CancellationToken iptal)
    {
        var yetki = YetkiyiAl(kullanici);
        return yetki is null ? null : await Bilgiler(Erisilebilir(yetki).AsNoTracking()
            .Where(kayit => kayit.Id == id), yetki.Admin || yetki.Veteriner).SingleOrDefaultAsync(iptal);
    }

    public async Task<RandevuSecenekleri> SecenekleriGetirAsync(ClaimsPrincipal kullanici, bool formIcin, CancellationToken iptal)
    {
        var yetki = YetkiyiAl(kullanici);
        if (yetki is null || !yetki.RezervasyonYapabilir) return new([], [], []);

        var hayvanlar = await Hayvanlar(yetki).AsNoTracking().OrderBy(hayvan => hayvan.Ad).ThenBy(hayvan => hayvan.Id)
            .Select(hayvan => new RandevuSecenegi(hayvan.Id, yetki.Admin
                ? hayvan.Ad + " — " + (hayvan.SahipKullanici.Email ?? hayvan.SahipKullanici.UserName)
                : hayvan.Ad)).ToListAsync(iptal);
        var hizmetler = formIcin || yetki.Admin
            ? await Hizmetler.AsNoTracking().Where(kayit => !formIcin || kayit.AktifMi)
                .OrderBy(kayit => kayit.Ad)
                .Select(kayit => new RandevuHizmetSecenegi(kayit.Id, kayit.Ad, kayit.SureDakika, kayit.UcretKurus))
                .ToListAsync(iptal)
            : [];
        var veterinerler = !formIcin && yetki.Admin
            ? await Veterinerler.AsNoTracking().OrderBy(kayit => kayit.AdSoyad)
                .Select(kayit => new RandevuSecenegi(kayit.Id, kayit.AdSoyad)).ToListAsync(iptal)
            : [];
        return new(hayvanlar, hizmetler, veterinerler);
    }

    public async Task<IReadOnlyList<RandevuSecenegi>> VeterinerleriGetirAsync(
        ClaimsPrincipal kullanici, int hizmetId, CancellationToken iptal)
    {
        if (YetkiyiAl(kullanici)?.RezervasyonYapabilir != true) return [];
        return await Veterinerler.AsNoTracking().Where(kayit => kayit.AktifMi &&
                kayit.VeterinerHizmetleri.Any(bag => bag.HizmetId == hizmetId && bag.Hizmet.AktifMi))
            .OrderBy(kayit => kayit.AdSoyad)
            .Select(kayit => new RandevuSecenegi(kayit.Id, kayit.AdSoyad)).ToListAsync(iptal);
    }

    private static bool Duzenlenebilir(Randevu kayit, DateTime simdi) =>
        kayit.Durum == RandevuDurumu.Bekliyor && kayit.BaslangicUtc > simdi;

    public async Task<RandevuKaydetmeSonucu> KaydetAsync(
        ClaimsPrincipal kullanici, int? id, RandevuGirdisi girdi, CancellationToken iptal)
    {
        Randevu? kaydedilen = null;
        RandevuKayitOzeti? ozet = null;
        var sonuc = await KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            var yetki = YetkiyiAl(kullanici);
            if (yetki?.RezervasyonYapabilir != true) return new(KayitBulunamadi: true);

            var simdi = DateTime.UtcNow;
            Randevu? kayit = null;
            if (id.HasValue)
            {
                kayit = await Erisilebilir(yetki).SingleOrDefaultAsync(randevu => randevu.Id == id, iptal);
                if (kayit is null) return new(KayitBulunamadi: true);
                if (!Duzenlenebilir(kayit, simdi)) return new("Yalnızca gelecekteki bekleyen randevular düzenlenebilir.");
            }

            if (girdi.BaslangicDakika is < 0 or >= 1440 || girdi.BaslangicDakika % SaatAdimi != 0)
                return new("Listeden geçerli bir randevu saati seçin.");

            var uygunluk = await UygunluguGetirAsync(yetki, kayit, girdi.EvcilHayvanId,
                girdi.HizmetId, girdi.VeterinerId, girdi.Tarih, simdi, iptal);
            if (uygunluk.Hata is not null) return uygunluk.Hata;
            var baslangic = RandevuZamani.UtcyeCevir(girdi.Tarih, girdi.BaslangicDakika);
            var bitis = baslangic.AddMinutes(uygunluk.Sure);
            var hata = uygunluk.Denetle(baslangic, bitis, simdi);
            if (hata is not null) return hata;

            if (kayit is null)
            {
                kayit = new() { Durum = RandevuDurumu.Bekliyor };
                veritabani.Randevular.Add(kayit);
            }
            kayit.EvcilHayvanId = girdi.EvcilHayvanId;
            kayit.HizmetId = girdi.HizmetId;
            kayit.VeterinerId = girdi.VeterinerId;
            kayit.BaslangicUtc = baslangic;
            kayit.BitisUtc = bitis;
            kayit.SureDakika = uygunluk.Sure;
            kayit.UcretKurus = uygunluk.Ucret;
            kaydedilen = kayit;
            ozet = new(0, uygunluk.Adlar.Hayvan!, uygunluk.Adlar.Veteriner, uygunluk.Adlar.Hizmet,
                baslangic, bitis, kayit.SureDakika, kayit.UcretKurus, kayit.Durum);
            return new();
        }, iptal);
        return new(sonuc, sonuc.Hata is null && !sonuc.KayitBulunamadi && ozet is not null
            ? ozet with { Id = kaydedilen!.Id } : null);
    }

    public Task<IslemSonucu> SilAsync(ClaimsPrincipal kullanici, int id, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            var yetki = YetkiyiAl(kullanici);
            if (yetki?.RezervasyonYapabilir != true) return new(KayitBulunamadi: true);
            var kayit = await Erisilebilir(yetki).SingleOrDefaultAsync(randevu => randevu.Id == id, iptal);
            if (kayit is null) return new(KayitBulunamadi: true);
            if (!Duzenlenebilir(kayit, DateTime.UtcNow)) return new("Yalnızca gelecekteki bekleyen randevular silinebilir.");
            veritabani.Randevular.Remove(kayit);
            return new();
        }, iptal);

    public Task<IslemSonucu> DurumuDegistirAsync(
        ClaimsPrincipal kullanici, int id, RandevuDurumu hedef, string? not, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            var yetki = YetkiyiAl(kullanici);
            if (yetki is null || (!yetki.Admin && !yetki.Veteriner)) return new(KayitBulunamadi: true);
            var kayit = await Erisilebilir(yetki).SingleOrDefaultAsync(randevu => randevu.Id == id, iptal);
            if (kayit is null) return new(KayitBulunamadi: true);

            var simdi = DateTime.UtcNow;
            switch (kayit.Durum, hedef)
            {
                case (RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi):
                    if (kayit.BaslangicUtc <= simdi) return new("Geçmiş randevular onaylanamaz.");
                    var yerel = RandevuZamani.YereleCevir(kayit.BaslangicUtc);
                    var uygunluk = await UygunluguGetirAsync(yetki, kayit, kayit.EvcilHayvanId,
                        kayit.HizmetId, kayit.VeterinerId, DateOnly.FromDateTime(yerel), simdi, iptal);
                    var hata = uygunluk.Hata ?? uygunluk.Denetle(kayit.BaslangicUtc, kayit.BitisUtc, simdi);
                    if (hata is not null) return hata;
                    break;
                case (RandevuDurumu.Bekliyor, RandevuDurumu.Reddedildi):
                    break;
                case (RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi) when yetki.Veteriner:
                    if (kayit.BitisUtc > simdi) return new("Randevu bitiş zamanı gelmeden tamamlanamaz.");
                    not = not?.Trim();
                    if (string.IsNullOrEmpty(not)) return new("Muayene notu boş bırakılamaz.");
                    if (not.Length > 2000) return new("Muayene notu en fazla 2000 karakter olabilir.");
                    kayit.MuayeneNotu = not;
                    break;
                default:
                    return new("Bu randevu için istenen durum değişikliği yapılamaz.");
            }

            kayit.Durum = hedef;
            return new();
        }, iptal);

    public Task<IslemSonucu> MuayeneNotunuKaydetAsync(
        ClaimsPrincipal kullanici, int id, string? not, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            var yetki = YetkiyiAl(kullanici);
            if (yetki?.Veteriner != true) return new(KayitBulunamadi: true);
            var kayit = await Erisilebilir(yetki).SingleOrDefaultAsync(randevu => randevu.Id == id, iptal);
            if (kayit is null) return new(KayitBulunamadi: true);
            if (kayit.Durum != RandevuDurumu.Tamamlandi) return new("Muayene notu yalnızca tamamlanan randevulara kaydedilebilir.");
            not = not?.Trim();
            if (string.IsNullOrEmpty(not)) return new("Muayene notu boş bırakılamaz.");
            if (not.Length > 2000) return new("Muayene notu en fazla 2000 karakter olabilir.");
            kayit.MuayeneNotu = not;
            return new();
        }, iptal);
}
