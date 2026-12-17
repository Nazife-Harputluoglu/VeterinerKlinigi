using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Kimlik;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

public sealed class AdminKayitInceleme(ApplicationDbContext veritabani, UserManager<IdentityUser> hesaplar)
{
    private IQueryable<IdentityUser> Uyeler
    {
        get
        {
            var rolAdi = hesaplar.NormalizeName(KullaniciRolleri.Uye);
            return from kullanici in hesaplar.Users.AsNoTracking()
                   join kullaniciRolu in veritabani.UserRoles on kullanici.Id equals kullaniciRolu.UserId
                   join rol in veritabani.Roles on kullaniciRolu.RoleId equals rol.Id
                   where rol.NormalizedName == rolAdi
                   select kullanici;
        }
    }

    private IQueryable<EvcilHayvan> Hayvanlar => veritabani.EvcilHayvanlar.AsNoTracking();

    public async Task<UyeListesi> UyeleriListeleAsync(string? eposta, CancellationToken iptal)
    {
        eposta = eposta?.Trim();
        var sorgu = Uyeler;
        if (!string.IsNullOrEmpty(eposta))
        {
            var aranan = hesaplar.NormalizeEmail(eposta)!;
            sorgu = sorgu.Where(uye => uye.NormalizedEmail != null && uye.NormalizedEmail.Contains(aranan));
        }

        var uyeler = await sorgu.OrderBy(uye => uye.Email).ThenBy(uye => uye.Id)
            .Select(uye => new UyeOzet(uye.Id, uye.Email,
                veritabani.EvcilHayvanlar.Count(hayvan => hayvan.SahipKullaniciId == uye.Id)))
            .ToListAsync(iptal);
        return new(eposta, uyeler);
    }

    public async Task<UyeDetayi?> UyeyiGetirAsync(string id, CancellationToken iptal)
    {
        var uye = await Uyeler.Where(kayit => kayit.Id == id)
            .Select(kayit => new { kayit.Email, kayit.UserName }).SingleOrDefaultAsync(iptal);
        if (uye is null) return null;

        var hayvanlar = await HayvanOzetleri(Hayvanlar.Where(hayvan => hayvan.SahipKullaniciId == id)).ToListAsync(iptal);
        return new(uye.Email, uye.UserName, hayvanlar);
    }

    public async Task<HayvanListesi> HayvanlariListeleAsync(string? ad, string? tur, string? sahip, CancellationToken iptal)
    {
        ad = ad?.Trim();
        tur = tur?.Trim();
        sahip = sahip?.Trim();
        var sorgu = Hayvanlar;
        if (!string.IsNullOrEmpty(ad)) sorgu = sorgu.Where(hayvan => hayvan.Ad.Contains(ad));
        if (!string.IsNullOrEmpty(tur)) sorgu = sorgu.Where(hayvan => hayvan.Tur.Contains(tur));
        if (!string.IsNullOrEmpty(sahip))
        {
            var eposta = hesaplar.NormalizeEmail(sahip)!;
            var kullaniciAdi = hesaplar.NormalizeName(sahip)!;
            sorgu = sorgu.Where(hayvan =>
                (hayvan.SahipKullanici.NormalizedEmail != null && hayvan.SahipKullanici.NormalizedEmail.Contains(eposta)) ||
                (hayvan.SahipKullanici.NormalizedUserName != null && hayvan.SahipKullanici.NormalizedUserName.Contains(kullaniciAdi)));
        }

        return new(ad, tur, sahip, await HayvanOzetleri(sorgu).ToListAsync(iptal));
    }

    public async Task<HayvanDetayi?> HayvaniGetirAsync(int id, CancellationToken iptal)
    {
        var hayvan = await HayvanOzetleri(Hayvanlar.Where(kayit => kayit.Id == id)).SingleOrDefaultAsync(iptal);
        if (hayvan is null) return null;

        var asilar = await veritabani.AsiKayitlari.AsNoTracking().Where(kayit => kayit.EvcilHayvanId == id)
            .OrderByDescending(kayit => kayit.UygulamaTarihi).ThenByDescending(kayit => kayit.Id)
            .Select(kayit => new HayvanAsiOzeti(kayit.Id, kayit.AsiAdi, kayit.UygulamaTarihi, kayit.SonrakiDozTarihi))
            .ToListAsync(iptal);
        var randevular = await veritabani.Randevular.AsNoTracking().Where(kayit => kayit.EvcilHayvanId == id)
            .OrderByDescending(kayit => kayit.BaslangicUtc).ThenByDescending(kayit => kayit.Id)
            .Select(kayit => new HayvanRandevuOzeti(kayit.Id, kayit.Hizmet.Ad, kayit.Veteriner.AdSoyad,
                kayit.BaslangicUtc, kayit.Durum))
            .ToListAsync(iptal);
        return new(hayvan, asilar, randevular);
    }

    private static IQueryable<HayvanOzet> HayvanOzetleri(IQueryable<EvcilHayvan> sorgu) =>
        sorgu.OrderBy(hayvan => hayvan.Ad).ThenBy(hayvan => hayvan.Id)
            .Select(hayvan => new HayvanOzet(hayvan.Id, hayvan.Ad, hayvan.Tur, hayvan.Irk,
                hayvan.SahipKullanici.Email ?? hayvan.SahipKullanici.UserName, hayvan.DogumTarihi, hayvan.AgirlikGram));
}
