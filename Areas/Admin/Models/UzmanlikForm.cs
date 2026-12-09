using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Areas.Admin.Models;

public sealed class UzmanlikForm
{
    [Display(Name = "Uzmanlık adı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;
}
