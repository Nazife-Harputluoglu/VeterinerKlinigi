using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Models;

public sealed class MusaitlikForm : SaatAraligiForm
{
    [Required(ErrorMessage = "Bir veteriner seçin.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçin.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Müsaitlik tarihini girin.")]
    [Display(Name = "Tarih")]
    [DataType(DataType.Date)]
    public DateOnly? Tarih { get; set; }

    public static MusaitlikForm Kayittan(VeterinerMusaitlik kayit) => new()
    {
        VeterinerId = kayit.VeterinerId,
        Tarih = kayit.Tarih,
        Baslangic = YonetimBicimleri.Saat(kayit.BaslangicDakika),
        Bitis = YonetimBicimleri.Saat(kayit.BitisDakika)
    };
}
