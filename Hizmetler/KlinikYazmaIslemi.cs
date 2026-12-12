using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Hizmetler;

internal static class KlinikYazmaIslemi
{
    internal static async Task<IslemSonucu> YurutAsync(
        ApplicationDbContext veritabani, ILogger gunluk,
        Func<Task<IslemSonucu>> islem, CancellationToken iptal)
    {
        try
        {
            // SQLite yazma işlemi doğrulama sorgularından önce başlar.
            await using var transaction = await veritabani.Database.BeginTransactionAsync(iptal);
            var sonuc = await islem();
            if (!sonuc.KayitBulunamadi && sonuc.Hata is null)
            {
                await veritabani.SaveChangesAsync(iptal);
                await transaction.CommitAsync(iptal);
            }

            return sonuc;
        }
        catch (Exception hata) when (hata is DbUpdateException or SqliteException)
        {
            gunluk.LogError(hata, "Klinik yönetiminde veritabanı işlemi tamamlanamadı.");
            var sqliteHatasi = hata as SqliteException ?? hata.InnerException as SqliteException;
            var cakisma = sqliteHatasi?.SqliteErrorCode is 5 or 6; // SQLITE_BUSY veya SQLITE_LOCKED
            return new("İşlem kaydedilemedi. Lütfen tekrar deneyin.")
            {
                HataTuru = cakisma ? IslemHataTuru.Cakisma : IslemHataTuru.Veritabani
            };
        }
    }
}
