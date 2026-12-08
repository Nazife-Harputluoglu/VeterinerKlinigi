using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Kimlik;

internal static class KimlikBaslangici
{
    internal static async Task HazirlaAsync(IServiceProvider servisler, IConfiguration yapilandirma)
    {
        await using var kapsam = servisler.CreateAsyncScope();
        var rolYoneticisi = kapsam.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = kapsam.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var veritabani = kapsam.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await using var islem = await veritabani.Database.BeginTransactionAsync();

        foreach (var rol in new[] { KullaniciRolleri.Admin, KullaniciRolleri.Veteriner, KullaniciRolleri.Uye })
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
            {
                BasariyiDogrula(await rolYoneticisi.CreateAsync(new IdentityRole(rol)), "Rol oluşturulamadı");
            }
        }

        var eposta = yapilandirma["BaslangicAdmin:Eposta"]?.Trim();
        var parola = yapilandirma["BaslangicAdmin:Parola"];
        if (!string.IsNullOrWhiteSpace(eposta) && !string.IsNullOrWhiteSpace(parola))
        {
            if (!new EmailAddressAttribute().IsValid(eposta) ||
                !eposta.EndsWith("@sakarya.edu.tr", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Başlangıç Admin e-postası sakarya.edu.tr adresi olmalıdır.");
            }

            var kullanici = await kullaniciYoneticisi.FindByEmailAsync(eposta);
            if (kullanici is null)
            {
                kullanici = new IdentityUser { UserName = eposta, Email = eposta };
                // Yalnızca yapılandırılmış başlangıç hesabının parolası bu yoldan kaydedilir.
                kullanici.PasswordHash = kullaniciYoneticisi.PasswordHasher.HashPassword(kullanici, parola);
                BasariyiDogrula(await kullaniciYoneticisi.CreateAsync(kullanici), "Başlangıç hesabı oluşturulamadı");
                BasariyiDogrula(await kullaniciYoneticisi.AddToRoleAsync(kullanici, KullaniciRolleri.Admin),
                    "Başlangıç hesabına Admin rolü atanamadı");
            }
            else if (!await kullaniciYoneticisi.IsInRoleAsync(kullanici, KullaniciRolleri.Admin))
            {
                throw new InvalidOperationException("Başlangıç Admin adresi başka bir hesap tarafından kullanılıyor.");
            }
        }

        await islem.CommitAsync();
    }

    private static void BasariyiDogrula(IdentityResult sonuc, string mesaj)
    {
        if (!sonuc.Succeeded)
        {
            var hataKodlari = string.Join(", ", sonuc.Errors.Select(hata => hata.Code));
            throw new InvalidOperationException($"{mesaj}. Hata kodları: {hataKodlari}");
        }
    }
}
