using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Dtos;

public sealed class RandevuListeFiltreDto
{
    [Range(1, int.MaxValue)] public int? HayvanId { get; set; }
    [Range(1, int.MaxValue)] public int? HizmetId { get; set; }
    [Range(1, int.MaxValue)] public int? VeterinerId { get; set; }
    [EnumDataType(typeof(RandevuDurumu))] public RandevuDurumu? Durum { get; set; }
    public string? BaslangicTarihi { get; set; }
    public string? BitisTarihi { get; set; }
}

public class UygunSaatSorgusuDto
{
    [Range(1, int.MaxValue)] public int HayvanId { get; set; }
    [Range(1, int.MaxValue)] public int HizmetId { get; set; }
    [Range(1, int.MaxValue)] public int VeterinerId { get; set; }
    [Required] public string Tarih { get; set; } = string.Empty;
}

public sealed class RandevuOlusturmaDto : UygunSaatSorgusuDto
{
    [Required] public string BaslangicSaati { get; set; } = string.Empty;
}

public sealed record RandevuKaynakDto(int Id, string Ad);

// Tarih alanı Türkiye'nin takvim tarihini, saat alanı yerel saati ifade eder.
public sealed record UygunRandevuSaatiDto(int Dakika, string Saat);
public sealed record UygunVeterinerDto(int Id, string Ad);
public sealed record RandevuOlusturulduDto(int Id, RandevuDurumu Durum);

public sealed record RandevuListeDto(
    int Id, RandevuKaynakDto EvcilHayvan, RandevuKaynakDto Veteriner, RandevuKaynakDto Hizmet,
    DateTime BaslangicUtc, DateTime BitisUtc, DateTimeOffset BaslangicTurkiye, DateTimeOffset BitisTurkiye,
    int SureDakika, long UcretKurus, RandevuDurumu Durum);

public sealed record RandevuDetayDto(
    int Id, RandevuKaynakDto EvcilHayvan, string HayvanTuru, string HayvanIrki,
    RandevuKaynakDto Veteriner, RandevuKaynakDto Hizmet,
    DateTime BaslangicUtc, DateTime BitisUtc, DateTimeOffset BaslangicTurkiye, DateTimeOffset BitisTurkiye,
    int SureDakika, long UcretKurus, RandevuDurumu Durum,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? MuayeneNotu);
