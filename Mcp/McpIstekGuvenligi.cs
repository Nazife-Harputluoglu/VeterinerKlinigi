using Microsoft.AspNetCore.Antiforgery;
using VeterinerKlinigi.Kimlik;

namespace VeterinerKlinigi.Mcp;

internal sealed class McpIstekGuvenligi(RequestDelegate sonraki)
{
    internal const string Adres = "/mcp";

    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        context.Response.Headers.CacheControl = "no-store";
        var istek = context.Request;
        var host = istek.Host.Host;
        var origin = istek.Headers.Origin;
        if ((!string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) && host is not ("127.0.0.1" or "[::1]")) ||
            (origin.Count > 0 && (origin.Count != 1 || !string.Equals(origin.ToString(),
                $"{istek.Scheme}://{istek.Host.ToUriComponent()}", StringComparison.OrdinalIgnoreCase))) ||
            context.User.IsInRole(KullaniciRolleri.Admin) || context.User.IsInRole(KullaniciRolleri.Veteriner))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if (HttpMethods.IsPost(istek.Method) && context.User.Identity?.IsAuthenticated == true &&
            context.User.IsInRole(KullaniciRolleri.Uye) && !await antiforgery.IsRequestValidAsync(context))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        await sonraki(context);
    }
}
