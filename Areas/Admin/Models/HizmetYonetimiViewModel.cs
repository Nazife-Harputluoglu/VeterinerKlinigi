using System.ComponentModel.DataAnnotations;
using System.Globalization;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Models;

public sealed record HizmetListesiViewModel(string? ArananAd, bool? Aktif, IReadOnlyList<Hizmet> Hizmetler);

public sealed class HizmetForm
{
    [Display(Name = "Hizmet adı")]
    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Süre (dakika)")]
    [Required(ErrorMessage = "Hizmet süresini girin.")]
    [Range(1, 1440, ErrorMessage = "Süre 1 ile 1440 dakika arasında olmalıdır.")]
    public int? SureDakika { get; set; }

    [Display(Name = "Ücret (TL)")]
    [Required(ErrorMessage = "Hizmet ücretini girin.")]
    [RegularExpression(@"[0-9]{1,17}(?:,[0-9]{1,2})?", ErrorMessage = "Ücreti negatif olmayan, en fazla iki ondalık basamakla girin. Örnek 125,50.")]
    public string Ucret { get; set; } = string.Empty;

    [Display(Name = "Aktif")]
    public bool AktifMi { get; set; } = true;

    public static HizmetForm Kayittan(Hizmet hizmet) => new()
    {
        Ad = hizmet.Ad,
        SureDakika = hizmet.SureDakika,
        Ucret = YonetimBicimleri.Ucret(hizmet.UcretKurus, "0.00"),
        AktifMi = hizmet.AktifMi
    };

    public bool KurusDegeriniAl(out long kurus)
    {
        kurus = 0;
        if (!decimal.TryParse(Ucret, NumberStyles.AllowDecimalPoint, YonetimBicimleri.Turkce, out var tl) ||
            tl < 0 || tl > long.MaxValue / 100m)
        {
            return false;
        }

        kurus = (long)(tl * 100m);
        return true;
    }
}
