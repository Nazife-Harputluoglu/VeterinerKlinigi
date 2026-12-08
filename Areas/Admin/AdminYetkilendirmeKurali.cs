using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using VeterinerKlinigi.Kimlik;

namespace VeterinerKlinigi.Areas.Admin;

internal sealed class AdminYetkilendirmeKurali : IControllerModelConvention
{
    public void Apply(ControllerModel controller)
    {
        if (controller.RouteValues.TryGetValue("area", out var alan) &&
            string.Equals(alan, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var secici in controller.Selectors)
            {
                secici.EndpointMetadata.Add(new AuthorizeAttribute(KullaniciRolleri.Admin));
            }
        }
    }
}
