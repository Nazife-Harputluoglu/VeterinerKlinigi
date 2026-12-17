using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Hizmetler;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
public sealed class EvcilHayvanlarController(AdminKayitInceleme kayitlar) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? ad, string? tur, string? sahip, CancellationToken iptal) =>
        View(await kayitlar.HayvanlariListeleAsync(ad, tur, sahip, iptal));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken iptal)
    {
        var hayvan = await kayitlar.HayvaniGetirAsync(id, iptal);
        return hayvan is null ? NotFound() : View(hayvan);
    }
}
