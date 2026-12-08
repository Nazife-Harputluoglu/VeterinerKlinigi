using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Models;

public sealed class GenelBakisViewModel
{
    public int ToplamVeteriner { get; init; }
    public int AktifVeteriner { get; init; }
    public int ToplamHizmet { get; init; }
    public int AktifHizmet { get; init; }
    public int ToplamUye { get; init; }
    public int ToplamEvcilHayvan { get; init; }
    public int ToplamRandevu { get; init; }
    public int BekleyenRandevu { get; init; }
    public int OnaylananRandevu { get; init; }
    public int TamamlananRandevu { get; init; }
    public IReadOnlyList<RandevuOzetiViewModel> SonRandevular { get; init; } = [];
}

public sealed record RandevuOzetiViewModel(
    string HayvanAdi,
    string VeterinerAdi,
    string HizmetAdi,
    DateTime BaslangicYerel,
    RandevuDurumu Durum);
