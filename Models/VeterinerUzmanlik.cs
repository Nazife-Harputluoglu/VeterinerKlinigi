using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class VeterinerUzmanlik
{
    [Display(Name = "Veteriner")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir {0} seçin.")]
    public int VeterinerId { get; set; }

    [Display(Name = "Uzmanlık")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir {0} seçin.")]
    public int UzmanlikId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;

    public Uzmanlik Uzmanlik { get; set; } = null!;
}
