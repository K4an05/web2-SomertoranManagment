using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Restoran.Mvc.Data;
using Restoran.Mvc.Hubs;
using Restoran.Mvc.Services;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

// >>> VERİTABANI BAĞLANTISI: appsettings.json > ConnectionStrings:Default
var connStr = cfg.GetConnectionString("Default")
    ?? throw new InvalidOperationException("appsettings.json içinde ConnectionStrings:Default tanımlanmalıdır.");
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connStr));

// Kimlik doğrulama: MVC için Cookie (varsayılan), REST API için JWT Bearer
var jwtKeyRaw = cfg["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKeyRaw) || jwtKeyRaw.Length < 32)
    throw new InvalidOperationException("appsettings.json içinde Jwt:Key en az 32 karakter olmalıdır.");
var jwtKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKeyRaw));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/giris";
        o.LogoutPath = "/cikis";
        o.AccessDeniedPath = "/erisim-engellendi";
        o.ExpireTimeSpan = TimeSpan.FromDays(7);
        o.SlidingExpiration = true;
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.Cookie.Name = "LezzetSofrasi.Auth";
    })
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            IssuerSigningKey = jwtKey
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<SlotService>();

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

// Başlangıçta veritabanı bağlantısını nazikçe kontrol et
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var log = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        if (await db.Database.CanConnectAsync())
            log.LogInformation("SQL Server bağlantısı başarılı.");
        else
            log.LogWarning("SQL Server bağlantısı kurulamadı. appsettings.json > ConnectionStrings:Default ayarını kontrol edin ve sql/full-schema.sql dosyasını çalıştırın.");
    }
    catch (Exception ex)
    {
        log.LogWarning("Veritabanı kontrol uyarısı: {Message}. sql/full-schema.sql dosyasını çalıştırdığınızdan emin olun.", ex.Message);
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/hata");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHub<ReviewHub>("/hubs/reviews");
app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
