using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.AspNetCore;
using VeterinerKlinigi.Api;
using VeterinerKlinigi.Areas.Admin;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.Kimlik;
using VeterinerKlinigi.Mcp;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddErrorDescriber<TurkceKimlikHatalari>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.ConfigureApplicationCookie(options =>
{
    var giriseYonlendir = options.Events.OnRedirectToLogin;
    var erisimEngelineYonlendir = options.Events.OnRedirectToAccessDenied;
    options.Events.OnRedirectToLogin = context =>
    {
        if (!context.Request.Path.StartsWithSegments("/api") && !context.Request.Path.StartsWithSegments(McpIstekGuvenligi.Adres))
            return giriseYonlendir(context);
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (!context.Request.Path.StartsWithSegments("/api") && !context.Request.Path.StartsWithSegments(McpIstekGuvenligi.Adres))
            return erisimEngelineYonlendir(context);
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(KullaniciRolleri.Admin, policy => policy.RequireRole(KullaniciRolleri.Admin));
    options.AddPolicy(KullaniciRolleri.Veteriner, policy =>
        policy.RequireRole(KullaniciRolleri.Veteriner).AddRequirements(new AktifVeterinerGereksinimi()));
    options.AddPolicy(KullaniciRolleri.Uye, policy => policy.RequireRole(KullaniciRolleri.Uye));
    options.AddPolicy(RandevuApiController.OkumaPolitikasi, policy =>
        policy.RequireRole(KullaniciRolleri.Admin, KullaniciRolleri.Uye, KullaniciRolleri.Veteriner)
            .RequireAssertion(async context =>
            {
                if (context.User.IsInRole(KullaniciRolleri.Admin) || !context.User.IsInRole(KullaniciRolleri.Veteriner))
                    return true;

                return context.Resource is HttpContext istek &&
                    (await istek.RequestServices.GetRequiredService<IAuthorizationService>()
                        .AuthorizeAsync(context.User, KullaniciRolleri.Veteriner)).Succeeded;
            }));
});
builder.Services.AddControllersWithViews(options =>
{
    options.Conventions.Add(new AdminYetkilendirmeKurali());
    TurkceDogrulamaMesajlari.Yapilandir(options);
});
builder.Services.AddScoped<IKlinikYonetimi, KlinikYonetimi>();
builder.Services.AddScoped<IHizmetYonetimi, HizmetYonetimi>();
builder.Services.AddScoped<IVeterinerYonetimi, VeterinerYonetimi>();
builder.Services.AddScoped<IUzmanlikYonetimi, UzmanlikYonetimi>();
builder.Services.AddScoped<IMusaitlikYonetimi, MusaitlikYonetimi>();
builder.Services.AddScoped<IEvcilHayvanYonetimi, EvcilHayvanYonetimi>();
builder.Services.AddScoped<AdminKayitInceleme>();
builder.Services.AddScoped<IAsiKaydiYonetimi, AsiKaydiYonetimi>();
builder.Services.AddScoped<IRandevuYonetimi, RandevuYonetimi>();
builder.Services.AddScoped<IAuthorizationHandler, AktifVeterinerYetkisi>();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
    .WithTools<KlinikAraclari>();

var app = builder.Build();

await KimlikBaslangici.HazirlaAsync(app.Services, app.Configuration);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseWhen(context => context.Request.Path.StartsWithSegments("/api"), api =>
{
    api.UseExceptionHandler(hata => hata.Run(context =>
        Results.Problem(statusCode: 500, title: "İşlem tamamlanamadı").ExecuteAsync(context)));
    api.UseStatusCodePages(async durum =>
    {
        var context = durum.HttpContext;
        var baslik = context.Response.StatusCode switch
        {
            400 => "Geçersiz istek veya güvenlik belirteci",
            401 => "Oturum açmanız gerekiyor",
            403 => "Bu işlem için yetkiniz yok",
            404 => "Kayıt bulunamadı",
            _ => null
        };
        await Results.Problem(statusCode: context.Response.StatusCode, title: baslik).ExecuteAsync(context);
    });
});

app.UseAuthentication();
app.UseWhen(context => context.Request.Path.StartsWithSegments(McpIstekGuvenligi.Adres),
    mcp => mcp.UseMiddleware<McpIstekGuvenligi>());
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllers();
app.MapMcp(McpIstekGuvenligi.Adres).RequireAuthorization(KullaniciRolleri.Uye);
// Stateless taşıma ayrı bir SSE akışı açmaz.
app.MapGet(McpIstekGuvenligi.Adres, (HttpContext context) =>
{
    context.Response.Headers.Allow = HttpMethods.Post;
    return Results.StatusCode(StatusCodes.Status405MethodNotAllowed);
}).RequireAuthorization(KullaniciRolleri.Uye);

app.MapAreaControllerRoute(
    name: "admin",
    areaName: "Admin",
    pattern: "Admin/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
