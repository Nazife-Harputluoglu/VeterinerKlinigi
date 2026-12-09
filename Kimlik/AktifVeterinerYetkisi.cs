using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Kimlik;

internal sealed class AktifVeterinerGereksinimi : IAuthorizationRequirement;

internal sealed class AktifVeterinerYetkisi(ApplicationDbContext veritabani, UserManager<IdentityUser> hesaplar)
    : AuthorizationHandler<AktifVeterinerGereksinimi>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, AktifVeterinerGereksinimi requirement)
    {
        var id = hesaplar.GetUserId(context.User);
        if (context.User.IsInRole(KullaniciRolleri.Veteriner) && id is not null &&
            await veritabani.Veterinerler.AnyAsync(kayit => kayit.KullaniciId == id && kayit.AktifMi))
        {
            context.Succeed(requirement);
        }
    }
}
