using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

public class HomeController(ApplicationDbContext veritabani) : Controller
{
    public async Task<IActionResult> Index(CancellationToken iptal)
    {
        var ad = await veritabani.Klinikler.Where(k => k.Id == 1).Select(k => k.Ad).SingleOrDefaultAsync(iptal);
        var hizmetler = await veritabani.Hizmetler.AsNoTracking().Where(h => h.KlinikId == 1 && h.AktifMi)
            .OrderBy(h => h.Ad).ThenBy(h => h.Id)
            .Select(h => new KlinikHizmeti(h.Ad, h.SureDakika, h.UcretKurus)).ToListAsync(iptal);
        var hekimler = await veritabani.Veterinerler.AsNoTracking().Where(v => v.KlinikId == 1 && v.AktifMi)
            .OrderBy(v => v.AdSoyad).ThenBy(v => v.Id)
            .Select(v => new KlinikHekimi(v.AdSoyad, v.VeterinerUzmanliklari
                .OrderBy(b => b.Uzmanlik.Ad).Select(b => b.Uzmanlik.Ad).ToList())).ToListAsync(iptal);
        var saatler = await veritabani.KlinikCalismaSaatleri.AsNoTracking().Where(s => s.KlinikId == 1)
            .OrderBy(s => s.Gun).ThenBy(s => s.BaslangicDakika)
            .Select(s => new KlinikSaatAraligi(s.Gun, s.BaslangicDakika, s.BitisDakika)).ToListAsync(iptal);
        return View(new KlinikAnaSayfa(ad, hizmetler, hekimler, saatler));
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
