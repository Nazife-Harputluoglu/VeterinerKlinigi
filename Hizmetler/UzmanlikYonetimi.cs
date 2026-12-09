using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

public interface IUzmanlikYonetimi
{
    Task<IReadOnlyList<Uzmanlik>> ListeleAsync(CancellationToken iptal);
    Task<Uzmanlik?> GetirAsync(int id, CancellationToken iptal);
    Task<IslemSonucu> KaydetAsync(int? id, string ad, CancellationToken iptal);
    Task<IslemSonucu> SilAsync(int id, CancellationToken iptal);
}

internal sealed class UzmanlikYonetimi(ApplicationDbContext veritabani, ILogger<UzmanlikYonetimi> gunluk) : IUzmanlikYonetimi
{
    private static readonly StringComparer AdKarsilastirici = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), true);

    public async Task<IReadOnlyList<Uzmanlik>> ListeleAsync(CancellationToken iptal) =>
        await veritabani.Uzmanliklar.AsNoTracking().OrderBy(kayit => kayit.Ad).ToListAsync(iptal);

    public Task<Uzmanlik?> GetirAsync(int id, CancellationToken iptal) =>
        veritabani.Uzmanliklar.AsNoTracking().SingleOrDefaultAsync(kayit => kayit.Id == id, iptal);

    public Task<IslemSonucu> KaydetAsync(int? id, string ad, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            ad = ad.Trim();
            if (ad.Length is < 1 or > 100)
            {
                return new("Uzmanlık adı 1 ile 100 karakter arasında olmalıdır.");
            }
            var digerAdlar = await veritabani.Uzmanliklar.Where(kayit => kayit.Id != id)
                .Select(kayit => kayit.Ad).ToListAsync(iptal);
            if (digerAdlar.Contains(ad, AdKarsilastirici))
            {
                return new("Bu adla kayıtlı bir uzmanlık var.");
            }
            if (id is int uzmanlikId)
            {
                var uzmanlik = await veritabani.Uzmanliklar.FindAsync([uzmanlikId], iptal);
                if (uzmanlik is null)
                {
                    return new(KayitBulunamadi: true);
                }
                uzmanlik.Ad = ad;
            }
            else
            {
                veritabani.Uzmanliklar.Add(new Uzmanlik { Ad = ad });
            }
            return new();
        }, iptal);

    public Task<IslemSonucu> SilAsync(int id, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            var uzmanlik = await veritabani.Uzmanliklar.FindAsync([id], iptal);
            if (uzmanlik is null)
            {
                return new(KayitBulunamadi: true);
            }
            if (await veritabani.VeterinerUzmanliklari.AnyAsync(bag => bag.UzmanlikId == id, iptal))
            {
                return new("Veterinere atanmış uzmanlık silinemez. Önce uzmanlık atamasını kaldırın.");
            }
            veritabani.Uzmanliklar.Remove(uzmanlik);
            return new();
        }, iptal);
}
