using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class VeterinerMusaitlik
{
    public int Id { get; set; }

    [Display(Name = "Veteriner")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir {0} seçin.")]
    public int VeterinerId { get; set; }

    [Display(Name = "Müsaitlik tarihi")]
    public DateOnly Tarih { get; set; }

    [Display(Name = "Başlangıç dakikası")]
    [Range(0, 1439, ErrorMessage = "{0}, {1} ile {2} arasında olmalıdır.")]
    public int BaslangicDakika { get; set; }

    [Display(Name = "Bitiş dakikası")]
    [Range(1, 1440, ErrorMessage = "{0}, {1} ile {2} arasında olmalıdır.")]
    public int BitisDakika { get; set; }

    public Veteriner Veteriner { get; set; } = null!;
}
