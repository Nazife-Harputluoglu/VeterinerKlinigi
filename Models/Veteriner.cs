using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Display(Name = "Klinik")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir {0} seçin.")]
    public int KlinikId { get; set; }

    [Display(Name = "Kullanıcı hesabı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public string KullaniciId { get; set; } = string.Empty;

    [Display(Name = "Ad soyad")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(120, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string AdSoyad { get; set; } = string.Empty;

    [Display(Name = "Aktif")]
    public bool AktifMi { get; set; } = true;

    public Klinik Klinik { get; set; } = null!;

    public IdentityUser Kullanici { get; set; } = null!;

    public ICollection<VeterinerHizmet> VeterinerHizmetleri { get; } = new List<VeterinerHizmet>();

    public ICollection<VeterinerUzmanlik> VeterinerUzmanliklari { get; } = new List<VeterinerUzmanlik>();

    public ICollection<VeterinerMusaitlik> Musaitlikler { get; } = new List<VeterinerMusaitlik>();

    public ICollection<Randevu> Randevular { get; } = new List<Randevu>();
}
