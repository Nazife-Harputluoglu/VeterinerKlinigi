using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

internal sealed class HizmetYonetimi(ApplicationDbContext veritabani, ILogger<HizmetYonetimi> gunluk) : IHizmetYonetimi
{
    private static readonly StringComparer AdKarsilastirici =
        StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    private IQueryable<Hizmet> KlinikHizmetleri =>
        veritabani.Hizmetler.Where(hizmet => hizmet.KlinikId == KlinikYonetimi.KlinikId);

    public async Task<IReadOnlyList<Hizmet>> ListeleAsync(string? ad, bool? aktif, CancellationToken iptal)
    {
        var sorgu = KlinikHizmetleri.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(ad))
        {
            var aranan = ad.Trim();
            sorgu = sorgu.Where(hizmet => hizmet.Ad.Contains(aranan));
        }

        if (aktif.HasValue)
        {
            sorgu = sorgu.Where(hizmet => hizmet.AktifMi == aktif.Value);
        }

        return await sorgu.OrderBy(hizmet => hizmet.Ad).ThenBy(hizmet => hizmet.Id).ToListAsync(iptal);
    }

    public Task<Hizmet?> GetirAsync(int id, CancellationToken iptal) =>
        KlinikHizmetleri.AsNoTracking().SingleOrDefaultAsync(hizmet => hizmet.Id == id, iptal);

    public Task<IslemSonucu> KaydetAsync(int? id, string ad, int sure, long ucretKurus, bool aktif, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            ad = ad.Trim();
            if (ad.Length is < 1 or > 100 || sure is < 1 or > 1440 || ucretKurus < 0)
            {
                return new("Hizmet adı, süre veya ücret geçersiz.");
            }

            Hizmet? hizmet = null;
            if (id is int hizmetId)
            {
                hizmet = await KlinikHizmetleri.SingleOrDefaultAsync(kayit => kayit.Id == hizmetId, iptal);
                if (hizmet is null)
                {
                    return new(KayitBulunamadi: true);
                }
            }

            var digerAdlar = await KlinikHizmetleri
                .Where(kayit => kayit.Id != id)
                .Select(kayit => kayit.Ad)
                .ToListAsync(iptal);
            if (digerAdlar.Contains(ad, AdKarsilastirici))
            {
                return new("Bu adla kayıtlı bir hizmet var.");
            }

            if (hizmet is not null && hizmet.AktifMi && !aktif)
            {
                var simdi = DateTime.UtcNow;
                var aktifRandevuVar = await veritabani.Randevular.AnyAsync(randevu =>
                    randevu.HizmetId == hizmet.Id && randevu.BaslangicUtc >= simdi &&
                    (randevu.Durum == RandevuDurumu.Bekliyor || randevu.Durum == RandevuDurumu.Onaylandi), iptal);
                if (aktifRandevuVar)
                {
                    return new("Gelecekte bekleyen veya onaylanan randevusu olan hizmet pasife alınamaz.");
                }
            }

            if (hizmet is null)
            {
                hizmet = new Hizmet { KlinikId = KlinikYonetimi.KlinikId };
                veritabani.Hizmetler.Add(hizmet);
            }

            hizmet.Ad = ad;
            hizmet.SureDakika = sure;
            hizmet.UcretKurus = ucretKurus;
            hizmet.AktifMi = aktif;
            return new();
        }, iptal);

    public Task<IslemSonucu> SilAsync(int id, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            var hizmet = await KlinikHizmetleri.SingleOrDefaultAsync(kayit => kayit.Id == id, iptal);
            if (hizmet is null)
            {
                return new(KayitBulunamadi: true);
            }

            if (await veritabani.Randevular.AnyAsync(randevu => randevu.HizmetId == id, iptal))
            {
                return new("Randevu kaydı bulunan hizmet silinemez. Gelecekte bekleyen veya onaylanan randevusu yoksa hizmeti pasife alabilirsiniz.");
            }

            if (await veritabani.VeterinerHizmetleri.AnyAsync(bag => bag.HizmetId == id, iptal))
            {
                return new("Bu hizmet veterinerlere atanmış olduğu için silinemez. Önce veteriner atamalarını kaldırınız.");
            }

            veritabani.Hizmetler.Remove(hizmet);
            return new();
        }, iptal);
}
