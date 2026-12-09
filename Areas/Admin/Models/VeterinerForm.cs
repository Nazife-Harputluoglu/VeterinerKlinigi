using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Models;

public class VeterinerForm
{
    [Display(Name = "Ad soyad")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(120, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string AdSoyad { get; set; } = string.Empty;

    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(256, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Eposta { get; set; } = string.Empty;

    [Display(Name = "Aktif")]
    public bool AktifMi { get; set; } = true;

    public int[] UzmanlikIds { get; set; } = [];
    public int[] HizmetIds { get; set; } = [];

    public static VeterinerForm Kayittan(Veteriner veteriner) => new()
    {
        AdSoyad = veteriner.AdSoyad,
        Eposta = veteriner.Kullanici.Email ?? string.Empty,
        AktifMi = veteriner.AktifMi,
        UzmanlikIds = veteriner.VeterinerUzmanliklari.Select(bag => bag.UzmanlikId).ToArray(),
        HizmetIds = veteriner.VeterinerHizmetleri.Select(bag => bag.HizmetId).ToArray()
    };
}

public sealed class VeterinerEklemeForm : VeterinerForm
{
    [Display(Name = "Başlangıç parolası")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [DataType(DataType.Password)]
    public string Parola { get; set; } = string.Empty;
}

public sealed record VeterinerListesiViewModel(
    IReadOnlyList<Veteriner> Veterinerler, IReadOnlyList<Uzmanlik> Uzmanliklar, IReadOnlyList<Hizmet> Hizmetler,
    string? Ad, int? Uzmanlik, int? Hizmet, bool? Aktif);
