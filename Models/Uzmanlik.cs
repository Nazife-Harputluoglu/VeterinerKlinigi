using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Uzmanlik
{
    public int Id { get; set; }

    [Display(Name = "Uzmanlık adı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    public ICollection<VeterinerUzmanlik> VeterinerUzmanliklari { get; } = new List<VeterinerUzmanlik>();
}
