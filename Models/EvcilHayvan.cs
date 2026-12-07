using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Display(Name = "Hayvan sahibi")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public string SahipKullaniciId { get; set; } = string.Empty;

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
    public DateOnly DogumTarihi { get; set; }

    [Display(Name = "Ağırlık (gram)")]
    [Range(1, int.MaxValue, ErrorMessage = "{0}, {1} ile {2} arasında olmalıdır.")]
    public int AgirlikGram { get; set; }

    public IdentityUser SahipKullanici { get; set; } = null!;

    public ICollection<AsiKaydi> AsiKayitlari { get; } = new List<AsiKaydi>();

    public ICollection<Randevu> Randevular { get; } = new List<Randevu>();
}
