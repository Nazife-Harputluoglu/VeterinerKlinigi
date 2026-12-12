using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.Kimlik;

namespace VeterinerKlinigi.Mcp;

[McpServerToolType]
public sealed class KlinikAraclari
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true, Destructive = false, Idempotent = true,
        OpenWorld = false, UseStructuredContent = true)]
    [Description("Aktif bir hizmet için Türkiye yerel tarihindeki uygun veterinerleri ve saatleri bulur. Tarih YYYY-MM-DD biçimindedir. Hayvan kimliği verilirse yalnızca üyenin kendi hayvanının çakışmaları da denetlenir. Veri yazmaz.")]
    public static async Task<UygunSaatlerSonucu> UygunSaatler(
        ClaimsPrincipal kullanici, UserManager<IdentityUser> hesaplar, IRandevuYonetimi randevular,
        CancellationToken iptal,
        [Description("Aktif hizmetin pozitif kayıt kimliği.")] int hizmetId,
        [Description("Türkiye yerel tarihi. YYYY-MM-DD biçiminde girin.")] string tarih,
        [Description("Üyenin kendi evcil hayvanının pozitif kayıt kimliği. Boş bırakılırsa hayvana özel kontrol yapılmaz.")] int? hayvanId = null)
    {
        UyeKimliginiAl(kullanici, hesaplar);
        if (hizmetId <= 0 || hayvanId is <= 0) throw new McpException("Geçerli, pozitif kayıt kimlikleri girin.");
        var gun = TarihiOku(tarih);
        var sonuc = await randevular.HizmetSaatleriniGetirAsync(kullanici, hizmetId, gun, hayvanId, iptal);
        if (sonuc.Hata is not null) throw AracHatasi(sonuc.Hata);
        var veterinerler = sonuc.Veterinerler.Select(kayit => new UygunVeterinerSaatleri(
            kayit.VeterinerId, kayit.Ad, kayit.Dakikalar.Select(SaatiYaz).ToArray())).ToArray();

        var aciklama = veterinerler.Length == 0 ? "Bu tarih için uygun saat bulunamadı. " : "";
        aciklama += hayvanId.HasValue
            ? "Seçilen hayvanın aktif randevuları da denetlendi."
            : "Genel uygunluk gösteriliyor. Hayvana özel randevu çakışmaları denetlenmedi.";
        return new(sonuc.Hizmet!, gun, hayvanId.HasValue, veterinerler, aciklama);
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true, Destructive = false, Idempotent = true,
        OpenWorld = false, UseStructuredContent = true)]
    [Description("Üyenin evcil hayvanına ait aşı geçmişini ve sonraki doz tarihlerini getirir. Birden fazla hayvan eşleşirse seçim için yalnızca üyenin kendi hayvanlarını listeler. Tarihler YYYY-MM-DD biçimindedir. Veri yazmaz.")]
    public static async Task<AsiTakvimiSonucu> AsiTakvimi(
        ClaimsPrincipal kullanici, UserManager<IdentityUser> hesaplar, IEvcilHayvanYonetimi hayvanlar,
        IAsiKaydiYonetimi asilar, CancellationToken iptal,
        [Description("Evcil hayvanın tam adı. Baş ve son boşluklar ile Türkçe büyük/küçük harf farkı dikkate alınmaz.")] string hayvanAdi,
        [Description("Aynı adlı hayvanları ayırt etmek için üyenin kendi hayvanının pozitif kimliği.")] int? hayvanId = null)
    {
        var sahipId = UyeKimliginiAl(kullanici, hesaplar);
        hayvanAdi = hayvanAdi?.Trim() ?? "";
        if (hayvanAdi.Length is < 1 or > 100 || hayvanId is <= 0)
            throw new McpException("Geçerli bir hayvan adı ve varsa pozitif hayvan kimliği girin.");

        EvcilHayvanBilgisi? hayvan;
        if (hayvanId is int id)
        {
            hayvan = await hayvanlar.GetirAsync(sahipId, id, iptal);
            if (hayvan is not null && !AdEslesiyor(hayvan.Ad, hayvanAdi)) hayvan = null;
        }
        else
        {
            var eslesenler = (await hayvanlar.ListeleAsync(sahipId, null, null, iptal))
                .Where(kayit => AdEslesiyor(kayit.Ad, hayvanAdi)).ToArray();
            if (eslesenler.Length > 1)
                return new(null, [], eslesenler.Select(HayvanOzetiniAl).ToArray(),
                    "Birden fazla hayvan eşleşti. Aracı doğru hayvan kimliğiyle yeniden çağırın.");
            hayvan = eslesenler.SingleOrDefault();
        }

        if (hayvan is null) throw new McpException("Evcil hayvan bulunamadı veya erişilemiyor.");
        var kayitlar = await asilar.UyeListeleAsync(sahipId, new(hayvan.Id, null, null, null), iptal);
        if (kayitlar is null) throw new McpException("Evcil hayvan bulunamadı veya erişilemiyor.");

        var bugun = EvcilHayvanYonetimi.Bugun;
        var asiSonucu = kayitlar.Select(kayit => new AsiTakvimKaydi(kayit.AsiAdi, kayit.UygulamaTarihi,
            kayit.SonrakiDozTarihi, AsiDozDurumu.Hesapla(kayit.SonrakiDozTarihi, bugun).Metin)).ToArray();
        return new(HayvanOzetiniAl(hayvan), asiSonucu, [],
            asiSonucu.Length == 0 ? "Bu hayvanın aşı kaydı bulunmuyor." : "Aşı kayıtları listelendi.");
    }

    [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false, Idempotent = false,
        OpenWorld = false, UseStructuredContent = true)]
    [Description("Bu araç veritabanında gerçek bir Bekliyor durumlu randevu kaydı oluşturur. Yalnızca kullanıcı randevu ayrıntılarını açıkça onayladıktan sonra çağırın. Tarih YYYY-MM-DD, Türkiye yerel başlangıç saati HH:mm biçimindedir. Tekrar çağrı yeni bir yazma isteğidir.")]
    public static async Task<RandevuAracSonucu> RandevuOlustur(
        ClaimsPrincipal kullanici, UserManager<IdentityUser> hesaplar, IRandevuYonetimi randevular,
        CancellationToken iptal,
        [Description("Oturumdaki üyenin evcil hayvanının pozitif kayıt kimliği.")] int hayvanId,
        [Description("Aktif hizmetin pozitif kayıt kimliği.")] int hizmetId,
        [Description("Hizmeti verebilen aktif veterinerin pozitif kayıt kimliği.")] int veterinerId,
        [Description("Türkiye yerel randevu tarihi. YYYY-MM-DD biçiminde girin.")] string tarih,
        [Description("Uygun saat listesinden seçilen Türkiye yerel başlangıç saati. HH:mm biçiminde girin.")] string baslangicSaati)
    {
        UyeKimliginiAl(kullanici, hesaplar);
        if (hayvanId <= 0 || hizmetId <= 0 || veterinerId <= 0)
            throw new McpException("Geçerli, pozitif kayıt kimlikleri girin.");
        var gun = TarihiOku(tarih);
        if (!TimeOnly.TryParseExact(baslangicSaati, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var saat))
            throw new McpException("Başlangıç saatini HH:mm biçiminde girin.");

        var sonuc = await randevular.KaydetAsync(kullanici, null, new(hayvanId, hizmetId, veterinerId, gun,
            saat.Hour * 60 + saat.Minute), iptal);
        if (sonuc.Kayit is not RandevuKayitOzeti kayit) throw AracHatasi(sonuc.Islem);
        return new(kayit.Id, kayit.HayvanAdi, kayit.VeterinerAdi, kayit.HizmetAdi,
            kayit.BaslangicUtc, kayit.BitisUtc, RandevuZamani.TurkiyeZamani(kayit.BaslangicUtc),
            RandevuZamani.TurkiyeZamani(kayit.BitisUtc), kayit.SureDakika, kayit.UcretKurus,
            "Bekliyor", "Randevu oluşturuldu.");
    }

    private static string UyeKimliginiAl(ClaimsPrincipal kullanici, UserManager<IdentityUser> hesaplar)
    {
        var id = hesaplar.GetUserId(kullanici);
        if (kullanici.Identity?.IsAuthenticated != true || string.IsNullOrEmpty(id) ||
            !kullanici.IsInRole(KullaniciRolleri.Uye) ||
            kullanici.IsInRole(KullaniciRolleri.Admin) || kullanici.IsInRole(KullaniciRolleri.Veteriner))
            throw new McpException("Bu aracı kullanmak için geçerli bir üye oturumu gerekir.");
        return id;
    }

    private static DateOnly TarihiOku(string tarih) =>
        DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun)
            ? gun : throw new McpException("Tarihi YYYY-MM-DD biçiminde girin.");

    private static string SaatiYaz(int dakika) =>
        new TimeOnly(dakika / 60, dakika % 60).ToString("HH:mm", CultureInfo.InvariantCulture);

    private static bool AdEslesiyor(string kayitliAd, string arananAd) =>
        Turkce.CompareInfo.Compare(kayitliAd, arananAd, CompareOptions.IgnoreCase) == 0;

    private static AsiHayvanOzeti HayvanOzetiniAl(EvcilHayvanBilgisi hayvan) =>
        new(hayvan.Id, hayvan.Ad, hayvan.Tur, hayvan.Irk, hayvan.DogumTarihi);

    private static McpException AracHatasi(IslemSonucu sonuc) =>
        sonuc.KayitBulunamadi || sonuc.HataTuru == IslemHataTuru.Bulunamadi
            ? new("Evcil hayvan veya randevu bulunamadı ya da erişilemiyor.")
            : sonuc.HataTuru switch
            {
                IslemHataTuru.Cakisma => new("Randevu uygunluk çatışması. " + sonuc.Hata),
                IslemHataTuru.Veritabani => new("İşlem tamamlanamadı. Lütfen tekrar deneyin."),
                _ => new(sonuc.Hata ?? "İstek geçersiz.")
            };
}
