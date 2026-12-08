using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

public interface IKlinikYonetimi
{
    Task<Klinik?> GetirAsync(CancellationToken iptal);
    Task<IslemSonucu> AdGuncelleAsync(string ad, CancellationToken iptal);
    Task<IReadOnlyList<KlinikCalismaSaati>> SaatleriGetirAsync(CancellationToken iptal);
    Task<KlinikCalismaSaati?> SaatGetirAsync(int id, CancellationToken iptal);
    Task<IslemSonucu> SaatKaydetAsync(int? id, DayOfWeek gun, int baslangic, int bitis, CancellationToken iptal);
    Task<IslemSonucu> SaatSilAsync(int id, CancellationToken iptal);
}
