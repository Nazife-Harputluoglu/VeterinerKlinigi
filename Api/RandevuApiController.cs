using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.Kimlik;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Api;

[ApiController]
[Route("api/randevular")]
[Authorize(Policy = OkumaPolitikasi)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RandevuApiController(IRandevuYonetimi yonetim) : ControllerBase
{
    public const string OkumaPolitikasi = "RandevuApiOkuma";
    private const string DetayRotasi = "ApiRandevuDetay";
    public const string UygunVeterinerRotasi = "ApiUygunVeterinerler";
    public const string UygunSaatRotasi = "ApiUygunSaatler";

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RandevuListeDto>>> Listele(
        [FromQuery] RandevuListeFiltreDto filtre, CancellationToken iptal)
    {
        var ilk = TarihOku(filtre.BaslangicTarihi);
        var son = TarihOku(filtre.BitisTarihi);
        if ((filtre.BaslangicTarihi is not null && ilk is null) ||
            (filtre.BitisTarihi is not null && son is null) || ilk > son)
            return Gecersiz("Geçerli bir tarih aralığı girin. Tarih biçimi YYYY-AA-GG olmalıdır.");

        var kayitlar = await yonetim.ListeleAsync(User,
            new(filtre.HayvanId, filtre.HizmetId, filtre.VeterinerId, filtre.Durum, ilk, son), iptal);
        return Ok(kayitlar.Select(kayit => new RandevuListeDto(
            kayit.Id, new(kayit.EvcilHayvanId, kayit.HayvanAdi),
            new(kayit.VeterinerId, kayit.VeterinerAdi), new(kayit.HizmetId, kayit.HizmetAdi),
            kayit.BaslangicUtc, kayit.BitisUtc,
            RandevuZamani.TurkiyeZamani(kayit.BaslangicUtc), RandevuZamani.TurkiyeZamani(kayit.BitisUtc),
            kayit.SureDakika, kayit.UcretKurus, kayit.Durum)));
    }

    [HttpGet("{id:int}", Name = DetayRotasi)]
    public async Task<ActionResult<RandevuDetayDto>> Detay(int id, CancellationToken iptal)
    {
        var kayit = await yonetim.GetirAsync(User, id, iptal);
        if (kayit is null) return Bulunamadi();

        return Ok(new RandevuDetayDto(kayit.Id, new(kayit.EvcilHayvanId, kayit.HayvanAdi),
            kayit.Tur, kayit.Irk, new(kayit.VeterinerId, kayit.VeterinerAdi), new(kayit.HizmetId, kayit.HizmetAdi),
            kayit.BaslangicUtc, kayit.BitisUtc,
            RandevuZamani.TurkiyeZamani(kayit.BaslangicUtc), RandevuZamani.TurkiyeZamani(kayit.BitisUtc),
            kayit.SureDakika, kayit.UcretKurus, kayit.Durum, kayit.MuayeneNotu));
    }

    [HttpGet("uygun-veterinerler", Name = UygunVeterinerRotasi)]
    [Authorize(Policy = KullaniciRolleri.Uye)]
    public async Task<ActionResult<IReadOnlyList<UygunVeterinerDto>>> UygunVeterinerler(
        [FromQuery, BindRequired, Range(1, int.MaxValue)] int hizmetId, CancellationToken iptal)
    {
        if (!UyeIslemiYapabilir()) return Forbid();
        var veterinerler = await yonetim.VeterinerleriGetirAsync(User, hizmetId, iptal);
        return Ok(veterinerler.Select(kayit => new UygunVeterinerDto(kayit.Id, kayit.Ad)));
    }

    [HttpGet("uygun-saatler", Name = UygunSaatRotasi)]
    [Authorize(Policy = KullaniciRolleri.Uye)]
    public async Task<ActionResult<IReadOnlyList<UygunRandevuSaatiDto>>> UygunSaatler(
        [FromQuery] UygunSaatSorgusuDto sorgu, CancellationToken iptal)
    {
        if (!UyeIslemiYapabilir()) return Forbid();
        var tarih = TarihOku(sorgu.Tarih);
        if (tarih is null) return Gecersiz("Tarihi YYYY-AA-GG biçiminde girin.");

        var sonuc = await yonetim.SaatleriGetirAsync(User, null,
            new(sorgu.HayvanId, sorgu.HizmetId, sorgu.VeterinerId, tarih.Value, 0), iptal);
        if (sonuc is null) return Bulunamadi();
        if (sonuc.Hata?.HataTuru == IslemHataTuru.Cakisma) return Ok(Array.Empty<UygunRandevuSaatiDto>());
        if (sonuc.Hata is not null) return HatayiDon(sonuc.Hata);
        return Ok(sonuc.Dakikalar.Select(dakika => new UygunRandevuSaatiDto(dakika,
            new TimeOnly(dakika / 60, dakika % 60).ToString("HH:mm", CultureInfo.InvariantCulture))));
    }

    [HttpPost]
    [Authorize(Policy = KullaniciRolleri.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<RandevuOlusturulduDto>> Olustur(
        [FromBody] RandevuOlusturmaDto istek, CancellationToken iptal)
    {
        if (!UyeIslemiYapabilir()) return Forbid();
        var tarih = TarihOku(istek.Tarih);
        if (tarih is null || !TimeOnly.TryParseExact(istek.BaslangicSaati, "HH:mm",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var saat))
            return Gecersiz("Tarihi YYYY-AA-GG ve başlangıç saatini SS:DD biçiminde girin.");

        var sonuc = await yonetim.KaydetAsync(User, null, new(istek.HayvanId, istek.HizmetId,
            istek.VeterinerId, tarih.Value, saat.Hour * 60 + saat.Minute), iptal);
        if (sonuc.Kayit is not RandevuKayitOzeti kayit) return HatayiDon(sonuc.Islem);

        return CreatedAtRoute(DetayRotasi, new { id = kayit.Id }, new RandevuOlusturulduDto(kayit.Id, kayit.Durum));
    }

    private bool UyeIslemiYapabilir() =>
        !User.IsInRole(KullaniciRolleri.Admin) && !User.IsInRole(KullaniciRolleri.Veteriner);

    private static DateOnly? TarihOku(string? metin) =>
        DateOnly.TryParseExact(metin, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tarih)
            ? tarih : null;

    private ObjectResult HatayiDon(IslemSonucu sonuc) =>
        sonuc.KayitBulunamadi || sonuc.HataTuru == IslemHataTuru.Bulunamadi ? Bulunamadi() :
        sonuc.HataTuru switch
        {
            IslemHataTuru.Cakisma => Problem(statusCode: 409, title: "Randevu uygunluk çatışması", detail: sonuc.Hata),
            IslemHataTuru.Veritabani => Problem(statusCode: 500, title: "İşlem tamamlanamadı"),
            _ => Gecersiz(sonuc.Hata ?? "Randevu isteği geçersiz.")
        };

    private ObjectResult Gecersiz(string mesaj) =>
        Problem(statusCode: 400, title: "Geçersiz istek", detail: mesaj);

    private ObjectResult Bulunamadi() =>
        Problem(statusCode: 404, title: "Kayıt bulunamadı");
}
