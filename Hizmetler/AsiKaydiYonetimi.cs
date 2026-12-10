using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

public interface IAsiKaydiYonetimi
{
    Task<IReadOnlyList<AsiKaydiBilgisi>> AdminListeleAsync(AsiFiltresi filtre, CancellationToken iptal);
    Task<IReadOnlyList<AsiKaydiBilgisi>?> UyeListeleAsync(string sahipId, AsiFiltresi filtre, CancellationToken iptal);
    Task<AsiKaydiBilgisi?> AdminGetirAsync(int id, CancellationToken iptal);
    Task<AsiKaydiBilgisi?> UyeGetirAsync(string sahipId, int id, CancellationToken iptal);
    Task<IReadOnlyList<AsiHayvanSecenegi>> AdminHayvanlariGetirAsync(CancellationToken iptal);
    Task<IslemSonucu> KaydetAsync(int? id, AsiKaydiGirdisi girdi, CancellationToken iptal);
    Task<IslemSonucu> SilAsync(int id, CancellationToken iptal);
}

public sealed record AsiFiltresi(int? EvcilHayvanId, string? AsiAdi, DateOnly? IlkTarih, DateOnly? SonTarih);
public sealed record AsiKaydiGirdisi(int EvcilHayvanId, string AsiAdi, DateOnly UygulamaTarihi, DateOnly SonrakiDozTarihi);
public sealed record AsiKaydiBilgisi(int Id, int EvcilHayvanId, string HayvanAdi, string? SahipEposta,
    string AsiAdi, DateOnly UygulamaTarihi, DateOnly SonrakiDozTarihi);
public sealed record AsiHayvanSecenegi(int Id, string Ad, string Sahip);

internal sealed class AsiKaydiYonetimi(ApplicationDbContext veritabani, ILogger<AsiKaydiYonetimi> gunluk)
    : IAsiKaydiYonetimi
{
    public Task<IReadOnlyList<AsiKaydiBilgisi>> AdminListeleAsync(AsiFiltresi filtre, CancellationToken iptal) =>
        ListeleAsync(veritabani.AsiKayitlari.AsNoTracking(), filtre, sahipGoster: true, iptal);

    public async Task<IReadOnlyList<AsiKaydiBilgisi>?> UyeListeleAsync(
        string sahipId, AsiFiltresi filtre, CancellationToken iptal)
    {
        if (filtre.EvcilHayvanId is int id && !await veritabani.EvcilHayvanlar
            .AnyAsync(hayvan => hayvan.Id == id && hayvan.SahipKullaniciId == sahipId, iptal))
        {
            return null;
        }

        return await ListeleAsync(UyeKayitlari(sahipId), filtre, sahipGoster: false, iptal);
    }

    public Task<AsiKaydiBilgisi?> AdminGetirAsync(int id, CancellationToken iptal) =>
        BilgilereDonustur(veritabani.AsiKayitlari.AsNoTracking().Where(kayit => kayit.Id == id), sahipGoster: true)
            .SingleOrDefaultAsync(iptal);

    public Task<AsiKaydiBilgisi?> UyeGetirAsync(string sahipId, int id, CancellationToken iptal) =>
        BilgilereDonustur(UyeKayitlari(sahipId).Where(kayit => kayit.Id == id), sahipGoster: false)
            .SingleOrDefaultAsync(iptal);

    public async Task<IReadOnlyList<AsiHayvanSecenegi>> AdminHayvanlariGetirAsync(CancellationToken iptal) =>
        await veritabani.EvcilHayvanlar.AsNoTracking()
            .OrderBy(hayvan => hayvan.Ad).ThenBy(hayvan => hayvan.Id)
            .Select(hayvan => new AsiHayvanSecenegi(hayvan.Id, hayvan.Ad,
                hayvan.SahipKullanici.Email ?? hayvan.SahipKullanici.UserName ?? "Sahip bilgisi bulunamadı"))
            .ToListAsync(iptal);

    public Task<IslemSonucu> KaydetAsync(int? id, AsiKaydiGirdisi girdi, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            var kayit = id.HasValue ? await veritabani.AsiKayitlari.FindAsync([id.Value], iptal) : null;
            if (id.HasValue && kayit is null)
            {
                return new(KayitBulunamadi: true);
            }

            var asiAdi = girdi.AsiAdi.Trim();
            if (asiAdi.Length is < 1 or > 100)
            {
                return new("Aşı adı 1 ile 100 karakter arasında olmalıdır.");
            }

            var dogum = await veritabani.EvcilHayvanlar.Where(hayvan => hayvan.Id == girdi.EvcilHayvanId)
                .Select(hayvan => (DateOnly?)hayvan.DogumTarihi).SingleOrDefaultAsync(iptal);
            if (dogum is null)
            {
                return new("Geçerli bir evcil hayvan seçin.");
            }
            if (girdi.UygulamaTarihi > EvcilHayvanYonetimi.Bugun)
            {
                return new("Aşı uygulama tarihi gelecekte olamaz.");
            }
            if (girdi.UygulamaTarihi < dogum.Value)
            {
                return new("Aşı uygulama tarihi hayvanın doğum tarihinden önce olamaz.");
            }
            if (girdi.SonrakiDozTarihi <= girdi.UygulamaTarihi)
            {
                return new("Sonraki doz tarihi uygulama tarihinden sonra olmalıdır.");
            }

            if (kayit is null)
            {
                kayit = new();
                veritabani.AsiKayitlari.Add(kayit);
            }

            kayit.EvcilHayvanId = girdi.EvcilHayvanId;
            kayit.AsiAdi = asiAdi;
            kayit.UygulamaTarihi = girdi.UygulamaTarihi;
            kayit.SonrakiDozTarihi = girdi.SonrakiDozTarihi;
            return new();
        }, iptal);

    public Task<IslemSonucu> SilAsync(int id, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            var kayit = await veritabani.AsiKayitlari.FindAsync([id], iptal);
            if (kayit is null)
            {
                return new(KayitBulunamadi: true);
            }
            veritabani.AsiKayitlari.Remove(kayit);
            return new();
        }, iptal);

    private IQueryable<AsiKaydi> UyeKayitlari(string sahipId) =>
        veritabani.AsiKayitlari.AsNoTracking().Where(kayit => kayit.EvcilHayvan.SahipKullaniciId == sahipId);

    private static IQueryable<AsiKaydiBilgisi> BilgilereDonustur(
        IQueryable<AsiKaydi> sorgu, bool sahipGoster) =>
        sorgu.Select(kayit => new AsiKaydiBilgisi(kayit.Id, kayit.EvcilHayvanId, kayit.EvcilHayvan.Ad,
            sahipGoster ? (kayit.EvcilHayvan.SahipKullanici.Email ?? kayit.EvcilHayvan.SahipKullanici.UserName) : null,
            kayit.AsiAdi, kayit.UygulamaTarihi, kayit.SonrakiDozTarihi));

    private static async Task<IReadOnlyList<AsiKaydiBilgisi>> ListeleAsync(
        IQueryable<AsiKaydi> sorgu, AsiFiltresi filtre, bool sahipGoster, CancellationToken iptal)
    {
        if (filtre.EvcilHayvanId is int hayvanId)
        {
            sorgu = sorgu.Where(kayit => kayit.EvcilHayvanId == hayvanId);
        }
        if (!string.IsNullOrWhiteSpace(filtre.AsiAdi))
        {
            var aranan = filtre.AsiAdi.Trim();
            sorgu = sorgu.Where(kayit => kayit.AsiAdi.Contains(aranan));
        }
        if (filtre.IlkTarih is DateOnly ilk)
        {
            sorgu = sorgu.Where(kayit => kayit.UygulamaTarihi >= ilk);
        }
        if (filtre.SonTarih is DateOnly son)
        {
            sorgu = sorgu.Where(kayit => kayit.UygulamaTarihi <= son);
        }

        var sirali = sorgu.OrderByDescending(kayit => kayit.UygulamaTarihi).ThenByDescending(kayit => kayit.Id);
        return await BilgilereDonustur(sirali, sahipGoster).ToListAsync(iptal);
    }
}
