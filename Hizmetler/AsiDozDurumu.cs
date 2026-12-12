namespace VeterinerKlinigi.Hizmetler;

internal static class AsiDozDurumu
{
    internal static (string Metin, int GunFarki) Hesapla(DateOnly dozTarihi, DateOnly bugun)
    {
        var fark = dozTarihi.DayNumber - bugun.DayNumber;
        return (fark < 0 ? "Tarihi geçmiş" : fark == 0 ? "Bugün" : "Yaklaşan", fark);
    }
}
