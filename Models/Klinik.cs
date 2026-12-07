using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Klinik
{
    public int Id { get; set; }

    [Display(Name = "Klinik adı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    public ICollection<KlinikCalismaSaati> CalismaSaatleri { get; } = new List<KlinikCalismaSaati>();

    public ICollection<Hizmet> Hizmetler { get; } = new List<Hizmet>();

    public ICollection<Veteriner> Veterinerler { get; } = new List<Veteriner>();
}
