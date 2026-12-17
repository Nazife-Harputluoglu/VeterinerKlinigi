using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Hizmetler;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
public sealed class UyelerController(AdminKayitInceleme kayitlar) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? eposta, CancellationToken iptal) =>
        View(await kayitlar.UyeleriListeleAsync(eposta, iptal));

    [HttpGet]
    public async Task<IActionResult> Details(string id, CancellationToken iptal)
    {
        var uye = await kayitlar.UyeyiGetirAsync(id, iptal);
        return uye is null ? NotFound() : View(uye);
    }
}
