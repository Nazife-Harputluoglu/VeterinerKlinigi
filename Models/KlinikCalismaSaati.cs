using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class KlinikCalismaSaati
{
    public int Id { get; set; }

    [Display(Name = "Klinik")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir {0} seçin.")]
    public int KlinikId { get; set; }

    [Display(Name = "Gün")]
    [Range(0, 6, ErrorMessage = "{0}, {1} ile {2} arasında olmalıdır.")]
    [EnumDataType(typeof(DayOfWeek), ErrorMessage = "Geçerli bir {0} seçin.")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç dakikası")]
    [Range(0, 1439, ErrorMessage = "{0}, {1} ile {2} arasında olmalıdır.")]
    public int BaslangicDakika { get; set; }

    [Display(Name = "Bitiş dakikası")]
    [Range(1, 1440, ErrorMessage = "{0}, {1} ile {2} arasında olmalıdır.")]
    public int BitisDakika { get; set; }

    public Klinik Klinik { get; set; } = null!;
}
