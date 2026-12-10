using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

public interface IEvcilHayvanYonetimi
{
    Task<IReadOnlyList<EvcilHayvanBilgisi>> ListeleAsync(
        string sahipId, string? ad, string? tur, CancellationToken iptal);
    Task<EvcilHayvanBilgisi?> GetirAsync(string sahipId, int id, CancellationToken iptal);
    Task<IslemSonucu> KaydetAsync(string sahipId, int? id, EvcilHayvanGirdisi girdi, CancellationToken iptal);
    Task<IslemSonucu> SilAsync(string sahipId, int id, CancellationToken iptal);
}

public sealed record EvcilHayvanBilgisi(int Id, string Ad, string Tur, string Irk, DateOnly DogumTarihi, int AgirlikGram);
public sealed record EvcilHayvanGirdisi(string Ad, string Tur, string Irk, DateOnly DogumTarihi, int AgirlikGram);

internal sealed class EvcilHayvanYonetimi(
    ApplicationDbContext veritabani, ILogger<EvcilHayvanYonetimi> gunluk) : IEvcilHayvanYonetimi
{
    private static readonly TimeZoneInfo TurkiyeSaati = TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");

    internal static DateOnly Bugun =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TurkiyeSaati));

    private IQueryable<EvcilHayvan> SahibeAit(string sahipId) =>
        veritabani.EvcilHayvanlar.Where(hayvan => hayvan.SahipKullaniciId == sahipId);

    private static IQueryable<EvcilHayvanBilgisi> BilgilereDonustur(IQueryable<EvcilHayvan> sorgu) =>
        sorgu.Select(hayvan => new EvcilHayvanBilgisi(
            hayvan.Id, hayvan.Ad, hayvan.Tur, hayvan.Irk, hayvan.DogumTarihi, hayvan.AgirlikGram));

    public async Task<IReadOnlyList<EvcilHayvanBilgisi>> ListeleAsync(
        string sahipId, string? ad, string? tur, CancellationToken iptal)
    {
        var sorgu = SahibeAit(sahipId).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(ad))
        {
            var arananAd = ad.Trim();
            sorgu = sorgu.Where(hayvan => hayvan.Ad.Contains(arananAd));
        }

        if (!string.IsNullOrWhiteSpace(tur))
        {
            var arananTur = tur.Trim();
            sorgu = sorgu.Where(hayvan => hayvan.Tur.Contains(arananTur));
        }

        return await BilgilereDonustur(sorgu.OrderBy(hayvan => hayvan.Ad).ThenBy(hayvan => hayvan.Id))
            .ToListAsync(iptal);
    }

    public Task<EvcilHayvanBilgisi?> GetirAsync(string sahipId, int id, CancellationToken iptal) =>
        BilgilereDonustur(SahibeAit(sahipId).AsNoTracking().Where(hayvan => hayvan.Id == id))
            .SingleOrDefaultAsync(iptal);

    public Task<IslemSonucu> KaydetAsync(string sahipId, int? id, EvcilHayvanGirdisi girdi, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            EvcilHayvan hayvan;
            if (id is int hayvanId)
            {
                var mevcut = await SahibeAit(sahipId).SingleOrDefaultAsync(kayit => kayit.Id == hayvanId, iptal);
                if (mevcut is null)
                {
                    return new(KayitBulunamadi: true);
                }
                hayvan = mevcut;
            }
            else
            {
                hayvan = new EvcilHayvan { SahipKullaniciId = sahipId };
            }

            var ad = girdi.Ad.Trim();
            var tur = girdi.Tur.Trim();
            var irk = girdi.Irk.Trim();
            if (ad.Length is < 1 or > 100 || tur.Length is < 1 or > 100 || irk.Length is < 1 or > 100)
            {
                return new("Hayvan adı, tür ve ırk 1 ile 100 karakter arasında olmalıdır.");
            }
            if (girdi.DogumTarihi > Bugun)
            {
                return new("Doğum tarihi gelecekte olamaz.");
            }
            if (girdi.AgirlikGram <= 0)
            {
                return new("Ağırlık sıfırdan büyük olmalıdır.");
            }
            if (id.HasValue && girdi.DogumTarihi > hayvan.DogumTarihi &&
                await veritabani.AsiKayitlari.AnyAsync(kayit =>
                    kayit.EvcilHayvanId == hayvan.Id && kayit.UygulamaTarihi < girdi.DogumTarihi, iptal))
            {
                return new("Doğum tarihi mevcut aşı kayıtlarının uygulama tarihinden sonra olamaz.");
            }

            hayvan.Ad = ad;
            hayvan.Tur = tur;
            hayvan.Irk = irk;
            hayvan.DogumTarihi = girdi.DogumTarihi;
            hayvan.AgirlikGram = girdi.AgirlikGram;
            if (!id.HasValue)
            {
                veritabani.EvcilHayvanlar.Add(hayvan);
            }
            return new();
        }, iptal);

    public Task<IslemSonucu> SilAsync(string sahipId, int id, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            var hayvan = await SahibeAit(sahipId).SingleOrDefaultAsync(kayit => kayit.Id == id, iptal);
            if (hayvan is null)
            {
                return new(KayitBulunamadi: true);
            }

            if (await veritabani.Randevular.AnyAsync(kayit => kayit.EvcilHayvanId == id, iptal))
            {
                return new("Randevu kaydı bulunan evcil hayvan silinemez.");
            }
            if (await veritabani.AsiKayitlari.AnyAsync(kayit => kayit.EvcilHayvanId == id, iptal))
            {
                return new("Aşı kaydı bulunan evcil hayvan silinemez.");
            }

            veritabani.EvcilHayvanlar.Remove(hayvan);
            return new();
        }, iptal);
}
