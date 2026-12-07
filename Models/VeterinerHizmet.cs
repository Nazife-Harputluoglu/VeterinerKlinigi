using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class VeterinerHizmet
{
    [Display(Name = "Veteriner")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir {0} seçin.")]
    public int VeterinerId { get; set; }

    [Display(Name = "Hizmet")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir {0} seçin.")]
    public int HizmetId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;

    public Hizmet Hizmet { get; set; } = null!;
}
