using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Evcil hayvan")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir {0} seçin.")]
    public int EvcilHayvanId { get; set; }

    [Display(Name = "Veteriner")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir {0} seçin.")]
    public int VeterinerId { get; set; }

    [Display(Name = "Hizmet")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir {0} seçin.")]
    public int HizmetId { get; set; }

    [Display(Name = "Başlangıç (UTC)")]
    public DateTime BaslangicUtc { get; set; }

    [Display(Name = "Bitiş (UTC)")]
    public DateTime BitisUtc { get; set; }

    [Display(Name = "Süre (dakika)")]
    [Range(1, 1440, ErrorMessage = "{0}, {1} ile {2} arasında olmalıdır.")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (kuruş)")]
    [Range(typeof(long), "0", "9223372036854775807", ErrorMessage = "{0} sıfır veya daha büyük olmalıdır.")]
    public long UcretKurus { get; set; }

    [Display(Name = "Randevu durumu")]
    [EnumDataType(typeof(RandevuDurumu), ErrorMessage = "Geçerli bir {0} seçin.")]
    public RandevuDurumu Durum { get; set; }

    [Display(Name = "Muayene notu")]
    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? MuayeneNotu { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    public Veteriner Veteriner { get; set; } = null!;

    public Hizmet Hizmet { get; set; } = null!;
}
