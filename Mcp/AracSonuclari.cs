using VeterinerKlinigi.Hizmetler;

namespace VeterinerKlinigi.Mcp;

public sealed record UygunSaatlerSonucu(
    RandevuHizmetSecenegi Hizmet, DateOnly Tarih, bool HayvanCakismasiDenetlendi,
    IReadOnlyList<UygunVeterinerSaatleri> Veterinerler, string Mesaj);
public sealed record UygunVeterinerSaatleri(int VeterinerId, string Ad, IReadOnlyList<string> BaslangicSaatleri);

public sealed record AsiTakvimiSonucu(
    AsiHayvanOzeti? Hayvan, IReadOnlyList<AsiTakvimKaydi> AsiKayitlari,
    IReadOnlyList<AsiHayvanOzeti> EslesenHayvanlar, string Mesaj);
public sealed record AsiHayvanOzeti(int Id, string Ad, string Tur, string Irk, DateOnly DogumTarihi);
public sealed record AsiTakvimKaydi(string AsiAdi, DateOnly UygulamaTarihi, DateOnly SonrakiDozTarihi, string SonrakiDozDurumu);

public sealed record RandevuAracSonucu(
    int Id, string HayvanAdi, string VeterinerAdi, string HizmetAdi, DateTime BaslangicUtc, DateTime BitisUtc,
    DateTimeOffset BaslangicTurkiye, DateTimeOffset BitisTurkiye, int SureDakika, long UcretKurus,
    string Durum, string Mesaj);
