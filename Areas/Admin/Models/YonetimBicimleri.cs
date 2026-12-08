using System.Globalization;

namespace VeterinerKlinigi.Areas.Admin.Models;

public static class YonetimBicimleri
{
    public static CultureInfo Turkce { get; } = CultureInfo.GetCultureInfo("tr-TR");

    public static IEnumerable<DayOfWeek> Gunler { get; } =
        Enum.GetValues<DayOfWeek>().OrderBy(gun => ((int)gun + 6) % 7);

    public static string GunAdi(DayOfWeek gun) => Turkce.DateTimeFormat.GetDayName(gun);
    public static string Saat(int dakika) => $"{dakika / 60:00}:{dakika % 60:00}";
    public static string Ucret(long kurus, string bicim = "N2") => (kurus / 100m).ToString(bicim, Turkce);
}
