using System.Security.Claims;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Hizmetler;

public interface IRandevuYonetimi
{
    Task<IReadOnlyList<RandevuBilgisi>> ListeleAsync(ClaimsPrincipal kullanici, RandevuFiltresi filtre, CancellationToken iptal);
    Task<VeterinerRandevuOzeti> VeterinerOzetiniGetirAsync(ClaimsPrincipal kullanici, CancellationToken iptal);
    Task<RandevuBilgisi?> GetirAsync(ClaimsPrincipal kullanici, int id, CancellationToken iptal);
    Task<RandevuSecenekleri> SecenekleriGetirAsync(ClaimsPrincipal kullanici, bool formIcin, CancellationToken iptal);
    Task<IReadOnlyList<RandevuSecenegi>> VeterinerleriGetirAsync(ClaimsPrincipal kullanici, int hizmetId, CancellationToken iptal);
    Task<RandevuSaatleri?> SaatleriGetirAsync(ClaimsPrincipal kullanici, int? id, RandevuGirdisi girdi, CancellationToken iptal);
    Task<RandevuGenelUygunluk> HizmetSaatleriniGetirAsync(
        ClaimsPrincipal kullanici, int hizmetId, DateOnly tarih, int? hayvanId, CancellationToken iptal);
    Task<RandevuKaydetmeSonucu> KaydetAsync(ClaimsPrincipal kullanici, int? id, RandevuGirdisi girdi, CancellationToken iptal);
    Task<IslemSonucu> SilAsync(ClaimsPrincipal kullanici, int id, CancellationToken iptal);
    Task<IslemSonucu> DurumuDegistirAsync(ClaimsPrincipal kullanici, int id, RandevuDurumu hedef, string? not, CancellationToken iptal);
    Task<IslemSonucu> MuayeneNotunuKaydetAsync(ClaimsPrincipal kullanici, int id, string? not, CancellationToken iptal);
}

public sealed record RandevuGirdisi(int EvcilHayvanId, int HizmetId, int VeterinerId, DateOnly Tarih, int BaslangicDakika);
public sealed record RandevuKaydetmeSonucu(IslemSonucu Islem, RandevuKayitOzeti? Kayit);
public sealed record RandevuKayitOzeti(int Id, string HayvanAdi, string VeterinerAdi, string HizmetAdi,
    DateTime BaslangicUtc, DateTime BitisUtc, int SureDakika, long UcretKurus, RandevuDurumu Durum);
public sealed record RandevuFiltresi(int? EvcilHayvanId, int? HizmetId, int? VeterinerId, RandevuDurumu? Durum,
    DateOnly? IlkTarih, DateOnly? SonTarih);

public sealed record VeterinerRandevuOzeti(int Bugunku, int Bekleyen, int Onaylanan, int Tamamlanan);

public sealed record RandevuSecenegi(int Id, string Ad);
public sealed record RandevuHizmetSecenegi(int Id, string Ad, int SureDakika, long UcretKurus);
public sealed record VeterinerSaatleri(int VeterinerId, string Ad, IReadOnlyList<int> Dakikalar);
public sealed record RandevuGenelUygunluk(
    RandevuHizmetSecenegi? Hizmet, IReadOnlyList<VeterinerSaatleri> Veterinerler, IslemSonucu? Hata = null);
public sealed record RandevuSecenekleri(
    IReadOnlyList<RandevuSecenegi> Hayvanlar,
    IReadOnlyList<RandevuHizmetSecenegi> Hizmetler,
    IReadOnlyList<RandevuSecenegi> Veterinerler);
public sealed record RandevuSaatleri(int SureDakika, long UcretKurus, IReadOnlyList<int> Dakikalar, string? Mesaj = null)
{
    public IslemSonucu? Hata { get; init; }
}

public sealed record RandevuBilgisi(int Id, int EvcilHayvanId, string HayvanAdi, string Tur, string Irk,
    string? Sahip, int VeterinerId, string VeterinerAdi, int HizmetId, string HizmetAdi,
    DateTime BaslangicUtc, DateTime BitisUtc, int SureDakika, long UcretKurus, RandevuDurumu Durum, string? MuayeneNotu);
