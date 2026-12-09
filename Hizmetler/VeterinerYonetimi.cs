using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Kimlik;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

public interface IVeterinerYonetimi
{
    Task<IReadOnlyList<Veteriner>> ListeleAsync(string? ad, int? uzmanlik, int? hizmet, bool? aktif, CancellationToken iptal);
    Task<Veteriner?> GetirAsync(int id, CancellationToken iptal);
    Task<IslemSonucu> KaydetAsync(int? id, VeterinerBilgileri bilgiler, CancellationToken iptal);
    Task<IslemSonucu> SilAsync(int id, CancellationToken iptal);
}

public sealed record VeterinerBilgileri(
    string AdSoyad, string Eposta, string? Parola, bool AktifMi,
    int[] UzmanlikIds, int[] HizmetIds);

internal sealed class VeterinerYonetimi(
    ApplicationDbContext veritabani, UserManager<IdentityUser> hesaplar,
    RoleManager<IdentityRole> rollerYonetimi, IConfiguration yapilandirma,
    ILogger<VeterinerYonetimi> gunluk) : IVeterinerYonetimi
{
    private IQueryable<Veteriner> KlinikVeterinerleri =>
        veritabani.Veterinerler.Where(kayit => kayit.KlinikId == KlinikYonetimi.KlinikId);

    private IQueryable<Veteriner> Profiller => KlinikVeterinerleri.AsNoTracking()
        .Include(kayit => kayit.Kullanici)
        .Include(kayit => kayit.VeterinerUzmanliklari).ThenInclude(bag => bag.Uzmanlik)
        .Include(kayit => kayit.VeterinerHizmetleri).ThenInclude(bag => bag.Hizmet)
        .AsSplitQuery();

    public async Task<IReadOnlyList<Veteriner>> ListeleAsync(
        string? ad, int? uzmanlik, int? hizmet, bool? aktif, CancellationToken iptal)
    {
        var sorgu = Profiller;
        if (!string.IsNullOrWhiteSpace(ad))
        {
            var aranan = ad.Trim();
            sorgu = sorgu.Where(kayit => kayit.AdSoyad.Contains(aranan));
        }
        if (uzmanlik.HasValue)
        {
            sorgu = sorgu.Where(kayit => kayit.VeterinerUzmanliklari.Any(bag => bag.UzmanlikId == uzmanlik));
        }
        if (hizmet.HasValue)
        {
            sorgu = sorgu.Where(kayit => kayit.VeterinerHizmetleri.Any(bag => bag.HizmetId == hizmet));
        }
        if (aktif.HasValue)
        {
            sorgu = sorgu.Where(kayit => kayit.AktifMi == aktif);
        }
        return await sorgu.OrderBy(kayit => kayit.AdSoyad).ThenBy(kayit => kayit.Id).ToListAsync(iptal);
    }

    public Task<Veteriner?> GetirAsync(int id, CancellationToken iptal) =>
        Profiller.SingleOrDefaultAsync(kayit => kayit.Id == id, iptal);

    public Task<IslemSonucu> KaydetAsync(int? id, VeterinerBilgileri bilgiler, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            var ad = bilgiler.AdSoyad.Trim();
            var eposta = bilgiler.Eposta.Trim();
            if (ad.Length is < 1 or > 120 || eposta.Length is < 1 or > 256)
            {
                return new("Veteriner adı veya e-posta adresi geçersiz.");
            }

            Veteriner? veteriner = null;
            if (id.HasValue)
            {
                veteriner = await KlinikVeterinerleri.Include(kayit => kayit.Kullanici)
                    .Include(kayit => kayit.VeterinerUzmanliklari)
                    .Include(kayit => kayit.VeterinerHizmetleri).AsSplitQuery()
                    .SingleOrDefaultAsync(kayit => kayit.Id == id, iptal);
                if (veteriner is null)
                {
                    return new(KayitBulunamadi: true);
                }
            }

            var uzmanlikIds = bilgiler.UzmanlikIds;
            var hizmetIds = bilgiler.HizmetIds;
            if (uzmanlikIds.Distinct().Count() != uzmanlikIds.Length || hizmetIds.Distinct().Count() != hizmetIds.Length)
            {
                return new("Aynı uzmanlığı veya hizmeti birden fazla kez seçemezsiniz.");
            }
            if (await veritabani.Uzmanliklar.CountAsync(kayit => uzmanlikIds.Contains(kayit.Id), iptal) != uzmanlikIds.Length)
            {
                return new("Seçilen uzmanlıklardan biri geçersiz.");
            }

            var eskiHizmetIds = veteriner?.VeterinerHizmetleri.Select(bag => bag.HizmetId).ToArray() ?? [];
            if (await veritabani.Hizmetler.CountAsync(kayit =>
                kayit.KlinikId == KlinikYonetimi.KlinikId && hizmetIds.Contains(kayit.Id) &&
                (kayit.AktifMi || eskiHizmetIds.Contains(kayit.Id)), iptal) != hizmetIds.Length)
            {
                return new("Yeni atamalarda yalnızca geçerli ve aktif hizmetler seçilebilir.");
            }

            if (veteriner is not null)
            {
                var kaldirilanlar = eskiHizmetIds.Except(hizmetIds).ToArray();
                var pasifeAliniyor = veteriner.AktifMi && !bilgiler.AktifMi;
                if ((pasifeAliniyor || kaldirilanlar.Length > 0) &&
                    await veritabani.GelecekAktifRandevular(DateTime.UtcNow)
                        .AnyAsync(kayit => kayit.VeterinerId == veteriner.Id &&
                            (pasifeAliniyor || kaldirilanlar.Contains(kayit.HizmetId)), iptal))
                {
                    return new("Bu değişiklik gelecekte bekleyen veya onaylanan bir randevuyu geçersiz bırakır.");
                }
            }

            if (string.Equals(eposta, yapilandirma["BaslangicAdmin:Eposta"]?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return new("Bu e-posta adresi veteriner hesabı için kullanılamıyor.");
            }
            var mevcutHesap = await hesaplar.FindByEmailAsync(eposta);
            if (mevcutHesap is not null && mevcutHesap.Id != veteriner?.KullaniciId)
            {
                return new("Bu e-posta adresi zaten kullanılıyor.");
            }

            if (veteriner is null)
            {
                if (string.IsNullOrEmpty(bilgiler.Parola))
                {
                    return new("Başlangıç parolası zorunludur.");
                }

                if (!await rollerYonetimi.RoleExistsAsync(KullaniciRolleri.Veteriner))
                {
                    return new("Veteriner rolü bulunamadı.");
                }
                var hesap = new IdentityUser { UserName = eposta, Email = eposta };
                var sonuc = await hesaplar.CreateAsync(hesap, bilgiler.Parola);
                if (!sonuc.Succeeded)
                {
                    return KimlikHatasi(sonuc);
                }
                sonuc = await hesaplar.AddToRoleAsync(hesap, KullaniciRolleri.Veteriner);
                if (!sonuc.Succeeded)
                {
                    return new("Veteriner rolü atanamadı.");
                }

                veteriner = new Veteriner { KlinikId = KlinikYonetimi.KlinikId, KullaniciId = hesap.Id };
                veritabani.Veterinerler.Add(veteriner);
            }
            else if (!string.Equals(veteriner.Kullanici.Email, eposta, StringComparison.Ordinal))
            {
                var hesap = veteriner.Kullanici;
                hesap.Email = eposta;
                hesap.UserName = eposta;
                hesap.EmailConfirmed = false;
                var sonuc = await hesaplar.UpdateSecurityStampAsync(hesap);
                if (!sonuc.Succeeded)
                {
                    return KimlikHatasi(sonuc);
                }
            }

            veteriner.AdSoyad = ad;
            veteriner.AktifMi = bilgiler.AktifMi;
            var eskiUzmanlikIds = veteriner.VeterinerUzmanliklari.Select(bag => bag.UzmanlikId).ToArray();
            veritabani.VeterinerUzmanliklari.RemoveRange(veteriner.VeterinerUzmanliklari
                .Where(bag => !uzmanlikIds.Contains(bag.UzmanlikId)).ToArray());
            veritabani.VeterinerHizmetleri.RemoveRange(veteriner.VeterinerHizmetleri
                .Where(bag => !hizmetIds.Contains(bag.HizmetId)).ToArray());
            foreach (var uzmanlikId in uzmanlikIds.Except(eskiUzmanlikIds))
            {
                veteriner.VeterinerUzmanliklari.Add(new VeterinerUzmanlik { UzmanlikId = uzmanlikId });
            }
            foreach (var hizmetId in hizmetIds.Except(eskiHizmetIds))
            {
                veteriner.VeterinerHizmetleri.Add(new VeterinerHizmet { HizmetId = hizmetId });
            }
            return new();
        }, iptal);

    public Task<IslemSonucu> SilAsync(int id, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            var veteriner = await KlinikVeterinerleri.Include(kayit => kayit.Kullanici)
                .SingleOrDefaultAsync(kayit => kayit.Id == id, iptal);
            if (veteriner is null)
            {
                return new(KayitBulunamadi: true);
            }
            if (await veritabani.Randevular.AnyAsync(kayit => kayit.VeterinerId == id, iptal))
            {
                return new("Randevu kaydı bulunan veteriner silinemez. Uygunsa pasife alabilirsiniz.");
            }
            var roller = await hesaplar.GetRolesAsync(veteriner.Kullanici);
            if (roller.Any(rol => rol != KullaniciRolleri.Veteriner) ||
                await veritabani.EvcilHayvanlar.AnyAsync(kayit => kayit.SahipKullaniciId == veteriner.KullaniciId, iptal))
            {
                return new("Hesabın başka bir rolü veya bağlı evcil hayvan kaydı bulunduğu için veteriner silinemez.");
            }

            veritabani.Veterinerler.Remove(veteriner);
            await veritabani.SaveChangesAsync(iptal);
            var sonuc = await hesaplar.DeleteAsync(veteriner.Kullanici);
            return sonuc.Succeeded ? new() : new("Veteriner hesabı silinemedi.");
        }, iptal);

    private static IslemSonucu KimlikHatasi(IdentityResult sonuc) =>
        new(string.Join(" ", sonuc.Errors.Select(hata => hata.Description).Distinct()));
}
