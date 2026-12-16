namespace VeterinerKlinigi.ViewModels;

public sealed record VeterinerPanelProfili(
    string AdSoyad, string? Eposta, string Klinik, IReadOnlyList<string> Uzmanliklar, IReadOnlyList<string> Hizmetler);
