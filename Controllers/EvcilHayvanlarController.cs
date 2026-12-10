using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.Kimlik;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Policy = KullaniciRolleri.Uye)]
[AutoValidateAntiforgeryToken]
public sealed class EvcilHayvanlarController(
    IEvcilHayvanYonetimi yonetim, UserManager<IdentityUser> hesaplar) : Controller
{
    private string SahipId { get; set; } = string.Empty;

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var id = hesaplar.GetUserId(User);
        if (string.IsNullOrEmpty(id) || User.IsInRole(KullaniciRolleri.Admin) || User.IsInRole(KullaniciRolleri.Veteriner))
        {
            context.Result = Forbid();
            return;
        }

        SahipId = id;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? ad, string? tur, CancellationToken iptal)
    {
        var kayitlar = await yonetim.ListeleAsync(SahipId, ad, tur, iptal);
        return View(new EvcilHayvanListesiViewModel(ad, tur,
            kayitlar.Select(kayit => new EvcilHayvanDetayViewModel(kayit)).ToList()));
    }

    [HttpGet]
    public IActionResult Create() => View(new EvcilHayvanForm());

    [HttpPost]
    public Task<IActionResult> Create(EvcilHayvanForm form, CancellationToken iptal) =>
        KaydetAsync(null, form, nameof(Create), iptal);

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id, CancellationToken iptal)
    {
        var hayvan = await yonetim.GetirAsync(SahipId, id, iptal);
        return hayvan is null ? NotFound() : View(new EvcilHayvanDetayViewModel(hayvan));
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id, CancellationToken iptal)
    {
        var hayvan = await yonetim.GetirAsync(SahipId, id, iptal);
        return hayvan is null ? NotFound() : View(EvcilHayvanForm.Kayittan(hayvan));
    }

    [HttpPost]
    public Task<IActionResult> Edit([FromRoute] int id, EvcilHayvanForm form, CancellationToken iptal) =>
        KaydetAsync(id, form, nameof(Edit), iptal);

    [HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken iptal)
    {
        var hayvan = await yonetim.GetirAsync(SahipId, id, iptal);
        return hayvan is null ? NotFound() : View(new EvcilHayvanDetayViewModel(hayvan));
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> SilOnayla([FromRoute] int id, CancellationToken iptal)
    {
        var sonuc = await yonetim.SilAsync(SahipId, id, iptal);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }
        if (sonuc.Hata is not null)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata);
            return await Delete(id, iptal);
        }

        TempData["EvcilHayvanBildirimi"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> KaydetAsync(int? id, EvcilHayvanForm form, string gorunum, CancellationToken iptal)
    {
        if (ModelState.IsValid)
        {
            if (!form.DogumTarihiniAl(out var tarih))
            {
                ModelState.AddModelError(nameof(form.DogumTarihi), "Geçerli bir doğum tarihi girin.");
            }
            if (!form.GramDegeriniAl(out var gram))
            {
                ModelState.AddModelError(nameof(form.Agirlik), "Ağırlık 0,001 ile 2147483,647 kg arasında olmalıdır.");
            }

            if (ModelState.IsValid)
            {
                var sonuc = await yonetim.KaydetAsync(SahipId, id,
                    new EvcilHayvanGirdisi(form.Ad, form.Tur, form.Irk, tarih, gram), iptal);
                if (sonuc.KayitBulunamadi)
                {
                    return NotFound();
                }
                if (sonuc.Hata is null)
                {
                    TempData["EvcilHayvanBildirimi"] = id.HasValue ? "Evcil hayvan kaydı güncellendi." : "Evcil hayvan eklendi.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, sonuc.Hata);
            }
        }

        // Geçersiz form gönderimlerinde de yabancı ve bulunmayan kayıtlar aynı yanıtı alır.
        if (id is int hayvanId && await yonetim.GetirAsync(SahipId, hayvanId, iptal) is null)
        {
            return NotFound();
        }
        return View(gorunum, form);
    }
}
