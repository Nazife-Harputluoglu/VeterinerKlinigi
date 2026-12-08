using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

public interface IHizmetYonetimi
{
    Task<IReadOnlyList<Hizmet>> ListeleAsync(string? ad, bool? aktif, CancellationToken iptal);
    Task<Hizmet?> GetirAsync(int id, CancellationToken iptal);
    Task<IslemSonucu> KaydetAsync(int? id, string ad, int sure, long ucretKurus, bool aktif, CancellationToken iptal);
    Task<IslemSonucu> SilAsync(int id, CancellationToken iptal);
}
