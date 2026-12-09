using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Models;

public sealed record KlinikYonetimiViewModel(string Ad, IReadOnlyList<KlinikCalismaSaati> Saatler);

public sealed class KlinikForm
{
    [Display(Name = "Klinik adı")]
    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Klinik adı en fazla 100 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;
}

public sealed class CalismaSaatiForm : SaatAraligiForm
{
    [Display(Name = "Gün")]
    [Required(ErrorMessage = "Bir gün seçin.")]
    [EnumDataType(typeof(DayOfWeek), ErrorMessage = "Geçerli bir gün seçin.")]
    public DayOfWeek? Gun { get; set; }

    public static CalismaSaatiForm Kayittan(KlinikCalismaSaati saat) => new()
    {
        Gun = saat.Gun,
        Baslangic = YonetimBicimleri.Saat(saat.BaslangicDakika),
        Bitis = YonetimBicimleri.Saat(saat.BitisDakika)
    };
}

public class SaatAraligiForm
{
    [Display(Name = "Başlangıç saati")]
    [Required(ErrorMessage = "Başlangıç saatini girin.")]
    [RegularExpression(@"(?:[01][0-9]|2[0-3]):[0-5][0-9]", ErrorMessage = "Başlangıç saatini SS:DD biçiminde girin.")]
    public string Baslangic { get; set; } = string.Empty;

    [Display(Name = "Bitiş saati")]
    [Required(ErrorMessage = "Bitiş saatini girin.")]
    [RegularExpression(@"(?:(?:[01][0-9]|2[0-3]):[0-5][0-9]|24:00)", ErrorMessage = "Bitiş saatini SS:DD biçiminde girin. Gün sonu için 24:00 kullanın.")]
    public string Bitis { get; set; } = string.Empty;

    public bool DakikalariAl(out int baslangic, out int bitis)
    {
        var baslangicGecerli = DakikaAl(Baslangic, 1439, out baslangic);
        return DakikaAl(Bitis, 1440, out bitis) && baslangicGecerli;
    }

    private static bool DakikaAl(string deger, int ustSinir, out int dakika)
    {
        dakika = 0;
        if (deger.Length != 5 || deger[2] != ':' ||
            !int.TryParse(deger.AsSpan(0, 2), out var saat) ||
            !int.TryParse(deger.AsSpan(3, 2), out var kalan) ||
            saat < 0 || kalan is < 0 or > 59)
        {
            return false;
        }

        dakika = saat * 60 + kalan;
        return dakika <= ustSinir;
    }
}
