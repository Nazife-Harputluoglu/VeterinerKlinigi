using System.ComponentModel.DataAnnotations;
using System.Globalization;
using VeterinerKlinigi.Hizmetler;

namespace VeterinerKlinigi.ViewModels;

public sealed class AsiFiltreForm
{
    [Display(Name = "Evcil hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Display(Name = "Aşı adı")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    public string? AsiAdi { get; set; }

    [Display(Name = "İlk uygulama tarihi")]
    public string? IlkTarih { get; set; }

    [Display(Name = "Son uygulama tarihi")]
    public string? SonTarih { get; set; }

    public AsiFiltresi? Donustur()
    {
        var ilk = AsiTarihleri.Oku(IlkTarih);
        var son = AsiTarihleri.Oku(SonTarih);
        if ((!string.IsNullOrEmpty(IlkTarih) && ilk is null) ||
            (!string.IsNullOrEmpty(SonTarih) && son is null) || ilk > son)
        {
            return null;
        }
        return new AsiFiltresi(EvcilHayvanId, AsiAdi, ilk, son);
    }
}

public sealed record AsiListesiViewModel(
    AsiFiltreForm Filtre, IReadOnlyList<AsiKaydiBilgisi> Kayitlar,
    IReadOnlyList<AsiHayvanSecenegi> Hayvanlar, DateOnly Bugun);

public sealed record AsiDetayViewModel(AsiKaydiBilgisi Kayit, DateOnly Bugun)
{
    public static (string Metin, string Sinif) DozDurumu(DateOnly dozTarihi, DateOnly bugun)
    {
        var durum = AsiDozDurumu.Hesapla(dozTarihi, bugun);
        return (durum.Metin, durum.GunFarki < 0 ? "text-bg-danger" :
            durum.GunFarki == 0 ? "text-bg-warning" : "text-bg-success");
    }
}

public sealed class AsiKaydiForm
{
    [Display(Name = "Evcil hayvan")]
    [Required(ErrorMessage = "Bir evcil hayvan seçin.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçin.")]
    public int? EvcilHayvanId { get; set; }

    [Display(Name = "Aşı adı")]
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    public string AsiAdi { get; set; } = string.Empty;

    [Display(Name = "Uygulama tarihi")]
    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    public string UygulamaTarihi { get; set; } = string.Empty;

    [Display(Name = "Sonraki doz tarihi")]
    [Required(ErrorMessage = "Sonraki doz tarihi zorunludur.")]
    public string SonrakiDozTarihi { get; set; } = string.Empty;

    public string EnGecUygulamaTarihi => AsiTarihleri.FormataYaz(EvcilHayvanYonetimi.Bugun);

    internal static AsiKaydiForm Kayittan(AsiKaydiBilgisi kayit) => new()
    {
        EvcilHayvanId = kayit.EvcilHayvanId,
        AsiAdi = kayit.AsiAdi,
        UygulamaTarihi = AsiTarihleri.FormataYaz(kayit.UygulamaTarihi),
        SonrakiDozTarihi = AsiTarihleri.FormataYaz(kayit.SonrakiDozTarihi)
    };
}

internal static class AsiTarihleri
{
    internal static DateOnly? Oku(string? deger) =>
        DateOnly.TryParseExact(deger, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tarih)
            ? tarih : null;

    internal static string FormataYaz(DateOnly tarih) => tarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
