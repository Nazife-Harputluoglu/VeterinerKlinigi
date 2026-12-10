using System.ComponentModel.DataAnnotations;
using System.Globalization;
using VeterinerKlinigi.Hizmetler;

namespace VeterinerKlinigi.ViewModels;

public sealed record EvcilHayvanListesiViewModel(
    string? Ad, string? Tur, IReadOnlyList<EvcilHayvanDetayViewModel> Hayvanlar);

public sealed record EvcilHayvanDetayViewModel(EvcilHayvanBilgisi Bilgi)
{
    public string Agirlik => EvcilHayvanForm.KilogramGoster(Bilgi.AgirlikGram);
}

public sealed class EvcilHayvanForm
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    [Display(Name = "Hayvan adı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Tür")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Tur { get; set; } = string.Empty;

    [Display(Name = "Irk")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Irk { get; set; } = string.Empty;

    [Display(Name = "Doğum tarihi")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public string DogumTarihi { get; set; } = string.Empty;

    [Display(Name = "Ağırlık (kg)")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [RegularExpression(@"(?=.*[1-9])[0-9]{1,7}(?:,[0-9]{1,3})?",
        ErrorMessage = "Ağırlığı sıfırdan büyük ve en fazla üç ondalık basamakla girin. Örnek 4,125.")]
    public string Agirlik { get; set; } = string.Empty;

    public string EnGecDogumTarihi => EvcilHayvanYonetimi.Bugun.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public bool DogumTarihiniAl(out DateOnly tarih) =>
        DateOnly.TryParseExact(DogumTarihi, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out tarih);

    public bool GramDegeriniAl(out int gram)
    {
        gram = 0;
        if (!decimal.TryParse(Agirlik, NumberStyles.AllowDecimalPoint, Turkce, out var kilogram) ||
            kilogram <= 0 || kilogram > int.MaxValue / 1000m)
        {
            return false;
        }

        var deger = kilogram * 1000m;
        if (deger != decimal.Truncate(deger))
        {
            return false;
        }

        gram = (int)deger;
        return true;
    }

    internal static string KilogramGoster(int gram) => (gram / 1000m).ToString("0.###", Turkce);

    internal static EvcilHayvanForm Kayittan(EvcilHayvanBilgisi hayvan) => new()
    {
        Ad = hayvan.Ad,
        Tur = hayvan.Tur,
        Irk = hayvan.Irk,
        DogumTarihi = hayvan.DogumTarihi.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        Agirlik = KilogramGoster(hayvan.AgirlikGram)
    };
}
