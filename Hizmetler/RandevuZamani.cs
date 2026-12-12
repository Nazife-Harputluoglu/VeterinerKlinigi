namespace VeterinerKlinigi.Hizmetler;

internal static class RandevuZamani
{
    private static readonly TimeZoneInfo TurkiyeSaati = TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");

    internal static DateTime YereleCevir(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, TurkiyeSaati);

    internal static DateTimeOffset TurkiyeZamani(DateTime utc) =>
        TimeZoneInfo.ConvertTime(new DateTimeOffset(utc), TurkiyeSaati);

    internal static DateTime UtcyeCevir(DateOnly tarih, int dakika = 0) =>
        TimeZoneInfo.ConvertTimeToUtc(tarih.ToDateTime(TimeOnly.MinValue).AddMinutes(dakika), TurkiyeSaati);
}
