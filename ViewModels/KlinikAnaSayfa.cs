namespace VeterinerKlinigi.ViewModels;

public sealed record KlinikAnaSayfa(string? Ad, IReadOnlyList<KlinikHizmeti> Hizmetler,
    IReadOnlyList<KlinikHekimi> Hekimler, IReadOnlyList<KlinikSaatAraligi> Saatler);

public sealed record KlinikHizmeti(string Ad, int SureDakika, long UcretKurus);
public sealed record KlinikHekimi(string Ad, IReadOnlyList<string> Uzmanliklar);
public sealed record KlinikSaatAraligi(DayOfWeek Gun, int Baslangic, int Bitis);
