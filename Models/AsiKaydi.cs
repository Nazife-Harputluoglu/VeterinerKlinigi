using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    [Display(Name = "Evcil hayvan")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir {0} seçin.")]
    public int EvcilHayvanId { get; set; }

    [Display(Name = "Aşı adı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string AsiAdi { get; set; } = string.Empty;

    [Display(Name = "Uygulama tarihi")]
    public DateOnly UygulamaTarihi { get; set; }

    [Display(Name = "Sonraki doz tarihi")]
    public DateOnly SonrakiDozTarihi { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;
}
