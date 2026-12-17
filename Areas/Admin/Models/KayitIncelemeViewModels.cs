namespace VeterinerKlinigi.Areas.Admin.Models;

public sealed record UyeOzet(string Id, string? Eposta, int HayvanSayisi);
public sealed record UyeListesi(string? Eposta, IReadOnlyList<UyeOzet> Uyeler);
public sealed record UyeDetayi(string? Eposta, string? KullaniciAdi, IReadOnlyList<HayvanOzet> Hayvanlar);

public sealed record HayvanOzet(int Id, string Ad, string Tur, string Irk,
    string? Sahip, DateOnly DogumTarihi, int AgirlikGram);
public sealed record HayvanListesi(string? Ad, string? Tur, string? Sahip, IReadOnlyList<HayvanOzet> Hayvanlar);
public sealed record HayvanDetayi(HayvanOzet Hayvan, IReadOnlyList<HayvanAsiOzeti> Asilar,
    IReadOnlyList<HayvanRandevuOzeti> Randevular);
public sealed record HayvanAsiOzeti(int Id, string Ad, DateOnly UygulamaTarihi, DateOnly SonrakiDozTarihi);
public sealed record HayvanRandevuOzeti(int Id, string Hizmet, string Veteriner, DateTime BaslangicUtc,
    VeterinerKlinigi.Models.RandevuDurumu Durum);
