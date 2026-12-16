using System.ComponentModel.DataAnnotations;
using System.Globalization;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

public sealed class RandevuForm
{
    [Display(Name = "Evcil hayvan")]
    [Required(ErrorMessage = "Bir evcil hayvan seçin.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçin.")]
    public int? EvcilHayvanId { get; set; }

    [Display(Name = "Hizmet")]
    [Required(ErrorMessage = "Bir hizmet seçin.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçin.")]
    public int? HizmetId { get; set; }

    [Display(Name = "Veteriner")]
    [Required(ErrorMessage = "Bir veteriner seçin.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçin.")]
    public int? VeterinerId { get; set; }

    [Display(Name = "Randevu tarihi")]
    [Required(ErrorMessage = "Randevu tarihini seçin.")]
    public string Tarih { get; set; } = string.Empty;

    [Display(Name = "Başlangıç saati")]
    [Required(ErrorMessage = "Uygun bir saat seçin.")]
    [Range(0, 1439, ErrorMessage = "Geçerli bir saat seçin.")]
    public int? BaslangicDakika { get; set; }

    internal static RandevuForm Kayittan(RandevuBilgisi kayit)
    {
        var yerel = RandevuZamani.YereleCevir(kayit.BaslangicUtc);
        return new() { EvcilHayvanId = kayit.EvcilHayvanId, VeterinerId = kayit.VeterinerId, HizmetId = kayit.HizmetId,
            Tarih = RandevuGorunumu.TarihDegeri(DateOnly.FromDateTime(yerel)), BaslangicDakika = yerel.Hour * 60 + yerel.Minute };
    }
}

public sealed class RandevuFiltreForm
{
    public int? EvcilHayvanId { get; set; }
    public int? VeterinerId { get; set; }
    public int? HizmetId { get; set; }
    public RandevuDurumu? Durum { get; set; }
    public string? IlkTarih { get; set; }
    public string? SonTarih { get; set; }

    internal RandevuFiltresi? Donustur()
    {
        var ilk = RandevuGorunumu.TarihOku(IlkTarih);
        var son = RandevuGorunumu.TarihOku(SonTarih);
        if ((!string.IsNullOrEmpty(IlkTarih) && ilk is null) || (!string.IsNullOrEmpty(SonTarih) && son is null) || ilk > son)
            return null;
        return new(EvcilHayvanId, HizmetId, VeterinerId, Durum, ilk, son);
    }
}

public sealed class MuayeneNotuForm
{
    [Required(ErrorMessage = "Muayene notu boş bırakılamaz.")]
    [Display(Name = "Muayene notu")]
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    public string? MuayeneNotu { get; set; }
}

public sealed record RandevuListesiViewModel(
    IReadOnlyList<RandevuBilgisi> Kayitlar, RandevuFiltreForm Filtre, RandevuSecenekleri Secenekler, string Rol);
public sealed record RandevuDetayViewModel(RandevuBilgisi Kayit, string Rol, DateTime SimdiUtc);

internal static class RandevuGorunumu
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");
    internal static string TarihDegeri(DateOnly tarih) => tarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    internal static DateOnly? TarihOku(string? tarih) =>
        DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var deger) ? deger : null;
    internal static string YerelZaman(DateTime utc) => RandevuZamani.YereleCevir(utc).ToString("dd.MM.yyyy HH:mm");
    internal static string Ucret(long kurus) => (kurus / 100m).ToString("N2", Turkce) + " TL";
    internal static string Saat(int dakika) => $"{dakika / 60:00}:{dakika % 60:00}";
    internal static (string Metin, string Renk) Durum(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => ("Bekliyor", "durum-bekliyor"),
        RandevuDurumu.Onaylandi => ("Onaylandı", "durum-onaylandi"),
        RandevuDurumu.Reddedildi => ("Reddedildi", "durum-reddedildi"),
        RandevuDurumu.Tamamlandi => ("Tamamlandı", "durum-tamamlandi"),
        _ => ("Bilinmiyor", "text-bg-secondary")
    };
}
