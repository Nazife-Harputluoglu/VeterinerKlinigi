using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

public interface IMusaitlikYonetimi
{
    Task<IReadOnlyList<VeterinerMusaitlik>> ListeleAsync(int? veterinerId, CancellationToken iptal);
    Task<VeterinerMusaitlik?> GetirAsync(int id, CancellationToken iptal);
    Task<IslemSonucu> KaydetAsync(int? id, int veterinerId, DateOnly tarih, int baslangic, int bitis, CancellationToken iptal);
    Task<IslemSonucu> SilAsync(int id, CancellationToken iptal);
}

internal sealed class MusaitlikYonetimi(ApplicationDbContext veritabani, ILogger<MusaitlikYonetimi> gunluk) : IMusaitlikYonetimi
{
    private static readonly TimeZoneInfo TurkiyeSaati = TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");

    private IQueryable<VeterinerMusaitlik> KlinikMusaitlikleri => veritabani.VeterinerMusaitlikleri
        .Where(kayit => kayit.Veteriner.KlinikId == KlinikYonetimi.KlinikId);

    public async Task<IReadOnlyList<VeterinerMusaitlik>> ListeleAsync(int? veterinerId, CancellationToken iptal)
    {
        var sorgu = KlinikMusaitlikleri.AsNoTracking().Include(kayit => kayit.Veteriner).AsQueryable();
        if (veterinerId.HasValue)
        {
            sorgu = sorgu.Where(kayit => kayit.VeterinerId == veterinerId.Value);
        }
        return await sorgu.OrderByDescending(kayit => kayit.Tarih).ThenBy(kayit => kayit.BaslangicDakika)
            .ThenBy(kayit => kayit.Id).ToListAsync(iptal);
    }

    public Task<VeterinerMusaitlik?> GetirAsync(int id, CancellationToken iptal) =>
        KlinikMusaitlikleri.AsNoTracking().Include(kayit => kayit.Veteriner)
            .SingleOrDefaultAsync(kayit => kayit.Id == id, iptal);

    public Task<IslemSonucu> KaydetAsync(int? id, int veterinerId, DateOnly tarih, int baslangic, int bitis, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            VeterinerMusaitlik? mevcut = null;
            if (id.HasValue)
            {
                mevcut = await KlinikMusaitlikleri.SingleOrDefaultAsync(kayit => kayit.Id == id, iptal);
                if (mevcut is null)
                {
                    return new(KayitBulunamadi: true);
                }
            }

            if (baslangic < 0 || bitis > 1440 || baslangic >= bitis)
            {
                return new("Başlangıç saati bitiş saatinden önce olmalıdır.");
            }
            var bugun = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TurkiyeSaati));
            if (tarih < bugun && (mevcut is null || mevcut.Tarih != tarih || mevcut.VeterinerId != veterinerId))
            {
                return new("Geçmiş tarih için yeni müsaitlik oluşturulamaz.");
            }
            if (tarih == DateOnly.MaxValue)
            {
                return new("Geçerli bir müsaitlik tarihi girin.");
            }
            if (!await veritabani.Veterinerler.AnyAsync(kayit =>
                kayit.Id == veterinerId && kayit.KlinikId == KlinikYonetimi.KlinikId, iptal))
            {
                return new("Geçerli bir veteriner seçin.");
            }
            if (!await veritabani.KlinikCalismaSaatleri.AnyAsync(saat =>
                saat.KlinikId == KlinikYonetimi.KlinikId && saat.Gun == tarih.DayOfWeek &&
                saat.BaslangicDakika <= baslangic && saat.BitisDakika >= bitis, iptal))
            {
                return new("Müsaitlik kliniğin açık olduğu bir çalışma aralığı içinde kalmalıdır.");
            }
            if (await KlinikMusaitlikleri.AnyAsync(kayit => kayit.Id != id && kayit.VeterinerId == veterinerId &&
                kayit.Tarih == tarih && kayit.BaslangicDakika < bitis && kayit.BitisDakika > baslangic, iptal))
            {
                return new("Bu saatler veterinerin başka bir müsaitlik aralığıyla çakışıyor.");
            }

            var onerilen = new VeterinerMusaitlik
            {
                VeterinerId = veterinerId, Tarih = tarih, BaslangicDakika = baslangic, BitisDakika = bitis
            };
            if (mevcut is null)
            {
                veritabani.VeterinerMusaitlikleri.Add(onerilen);
            }
            else
            {
                if (await RandevuEngeliVarAsync(mevcut, onerilen, iptal))
                {
                    return new("Bu değişiklik gelecekte bekleyen veya onaylanan bir randevuyu müsaitlik dışında bırakır.");
                }
                mevcut.VeterinerId = veterinerId;
                mevcut.Tarih = tarih;
                mevcut.BaslangicDakika = baslangic;
                mevcut.BitisDakika = bitis;
            }
            return new();
        }, iptal);

    public Task<IslemSonucu> SilAsync(int id, CancellationToken iptal) =>
        KlinikYazmaIslemi.YurutAsync(veritabani, gunluk, async () =>
        {
            var mevcut = await KlinikMusaitlikleri.SingleOrDefaultAsync(kayit => kayit.Id == id, iptal);
            if (mevcut is null)
            {
                return new(KayitBulunamadi: true);
            }
            if (await RandevuEngeliVarAsync(mevcut, null, iptal))
            {
                return new("Bu aralık silinirse gelecekte bekleyen veya onaylanan bir randevu müsaitlik dışında kalır.");
            }
            veritabani.VeterinerMusaitlikleri.Remove(mevcut);
            return new();
        }, iptal);

    private async Task<bool> RandevuEngeliVarAsync(
        VeterinerMusaitlik mevcut, VeterinerMusaitlik? onerilen, CancellationToken iptal)
    {
        var (baslangic, bitis) = UtcAraligi(mevcut);
        var randevular = veritabani.GelecekAktifRandevular(DateTime.UtcNow)
            .Where(kayit => kayit.VeterinerId == mevcut.VeterinerId &&
                kayit.BaslangicUtc >= baslangic && kayit.BitisUtc <= bitis);
        if (onerilen is not null && onerilen.VeterinerId == mevcut.VeterinerId && onerilen.Tarih == mevcut.Tarih)
        {
            var (yeniBaslangic, yeniBitis) = UtcAraligi(onerilen);
            randevular = randevular.Where(kayit => kayit.BaslangicUtc < yeniBaslangic || kayit.BitisUtc > yeniBitis);
        }
        // Aynı hekimin aralıkları çakışamadığı için bu aralıktaki randevuyu başka bir aralık kapsayamaz.
        return await randevular.AnyAsync(iptal);
    }

    private static (DateTime Baslangic, DateTime Bitis) UtcAraligi(VeterinerMusaitlik kayit)
    {
        var geceYarisi = kayit.Tarih.ToDateTime(TimeOnly.MinValue);
        return (
            TimeZoneInfo.ConvertTimeToUtc(geceYarisi.AddMinutes(kayit.BaslangicDakika), TurkiyeSaati),
            TimeZoneInfo.ConvertTimeToUtc(geceYarisi.AddMinutes(kayit.BitisDakika), TurkiyeSaati));
    }
}
