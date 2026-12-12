namespace VeterinerKlinigi.Hizmetler;

public sealed record IslemSonucu(string? Hata = null, bool KayitBulunamadi = false)
{
    public IslemHataTuru HataTuru { get; init; }
}

public enum IslemHataTuru
{
    Dogrulama,
    Bulunamadi,
    Cakisma,
    Veritabani
}
