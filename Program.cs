using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Areas.Admin;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Hizmetler;
using VeterinerKlinigi.Kimlik;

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
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(KullaniciRolleri.Admin, policy => policy.RequireRole(KullaniciRolleri.Admin));
    options.AddPolicy(KullaniciRolleri.Veteriner, policy =>
        policy.RequireRole(KullaniciRolleri.Veteriner).AddRequirements(new AktifVeterinerGereksinimi()));
    options.AddPolicy(KullaniciRolleri.Uye, policy => policy.RequireRole(KullaniciRolleri.Uye));
});
builder.Services.AddControllersWithViews(options =>
    options.Conventions.Add(new AdminYetkilendirmeKurali()));
builder.Services.AddScoped<IKlinikYonetimi, KlinikYonetimi>();
builder.Services.AddScoped<IHizmetYonetimi, HizmetYonetimi>();
builder.Services.AddScoped<IVeterinerYonetimi, VeterinerYonetimi>();
builder.Services.AddScoped<IUzmanlikYonetimi, UzmanlikYonetimi>();
builder.Services.AddScoped<IMusaitlikYonetimi, MusaitlikYonetimi>();
builder.Services.AddScoped<IEvcilHayvanYonetimi, EvcilHayvanYonetimi>();
builder.Services.AddScoped<IAsiKaydiYonetimi, AsiKaydiYonetimi>();
builder.Services.AddScoped<IRandevuYonetimi, RandevuYonetimi>();
builder.Services.AddScoped<IAuthorizationHandler, AktifVeterinerYetkisi>();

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

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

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
