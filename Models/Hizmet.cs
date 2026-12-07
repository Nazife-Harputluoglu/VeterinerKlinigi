using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Hizmet
{
    public int Id { get; set; }

    [Display(Name = "Klinik")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir {0} seçin.")]
    public int KlinikId { get; set; }

    [Display(Name = "Hizmet adı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Süre (dakika)")]
    [Range(1, 1440, ErrorMessage = "{0}, {1} ile {2} arasında olmalıdır.")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (kuruş)")]
    [Range(typeof(long), "0", "9223372036854775807", ErrorMessage = "{0} sıfır veya daha büyük olmalıdır.")]
    public long UcretKurus { get; set; }

    [Display(Name = "Aktif")]
    public bool AktifMi { get; set; } = true;

    public Klinik Klinik { get; set; } = null!;

    public ICollection<VeterinerHizmet> VeterinerHizmetleri { get; } = new List<VeterinerHizmet>();

    public ICollection<Randevu> Randevular { get; } = new List<Randevu>();
}
