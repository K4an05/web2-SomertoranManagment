using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Restoran.Mvc.Data;
using Restoran.Mvc.Models;
using Restoran.Mvc.Services;

namespace Restoran.Mvc.Controllers;

public class AuthController(AppDbContext db, IConfiguration cfg, EmailService emailService) : Controller
{
    private static readonly ConfigurationManager<OpenIdConnectConfiguration> AppleOidc =
        new("https://appleid.apple.com/.well-known/openid-configuration", new OpenIdConnectConfigurationRetriever());

    private static string Norm(string email) => email.Trim().ToLowerInvariant();

    private async Task SignInUserAsync(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, string.IsNullOrWhiteSpace(user.Role) ? "User" : user.Role)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7) });
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    [HttpGet("/giris")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Reservations");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("/giris"), ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginViewModel m)
    {
        if (!ModelState.IsValid) return View(m);
        var email = Norm(m.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user?.PasswordHash is not { } hash || !BCrypt.Net.BCrypt.Verify(m.Password, hash))
        {
            ModelState.AddModelError("", "Gmail / e-posta veya şifre hatalı.");
            return View(m);
        }
        await SignInUserAsync(user);
        TempData["Success"] = $"Hoş geldiniz, {user.Name}.";
        if (!string.IsNullOrWhiteSpace(m.ReturnUrl) && Url.IsLocalUrl(m.ReturnUrl))
            return Redirect(m.ReturnUrl);
        return user.Role == "Admin" ? RedirectToAction("Index", "Admin") : RedirectToAction("Index", "Reservations");
    }

    [HttpGet("/uye-ol")]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Reservations");
        return View(new RegisterViewModel());
    }

    [HttpPost("/uye-ol"), ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterViewModel m)
    {
        if (!ModelState.IsValid) return View(m);
        var email = Norm(m.Email);
        if (await db.Users.AnyAsync(u => u.Email == email))
        {
            ModelState.AddModelError(nameof(m.Email), "Bu e-posta zaten kayıtlı. Giriş yapabilirsiniz.");
            return View(m);
        }
        var user = new User
        {
            Name = m.Name.Trim(),
            Email = email,
            Phone = m.Phone?.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(m.Password),
            Role = "User"
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        await SignInUserAsync(user);
        TempData["Success"] = "Hesabınız oluşturuldu. Hoş geldiniz!";
        return RedirectToAction("Index", "Reservations");
    }

    [HttpPost("/cikis"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Çıkış yapıldı.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet("/sifremi-unuttum")]
    public IActionResult Forgot() => View(new ForgotPasswordViewModel());

    [HttpPost("/sifremi-unuttum"), ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> Forgot(ForgotPasswordViewModel m)
    {
        if (!ModelState.IsValid) return View(m);
        var email = Norm(m.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is not null)
        {
            var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            user.ResetCodeHash = BCrypt.Net.BCrypt.HashPassword(code);
            user.ResetExpires = DateTime.UtcNow.AddMinutes(10);
            user.ResetAttempts = 0;
            await db.SaveChangesAsync();
            await emailService.SendResetCodeAsync(user.Email, code);
        }
        TempData["Success"] = "E-posta kayıtlıysa 6 haneli doğrulama kodu gönderildi.";
        return RedirectToAction(nameof(Reset), new { email });
    }

    [HttpGet("/sifre-sifirla")]
    public IActionResult Reset(string? email = null) => View(new ResetPasswordViewModel { Email = email ?? "" });

    [HttpPost("/sifre-sifirla"), ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> Reset(ResetPasswordViewModel m)
    {
        if (!ModelState.IsValid) return View(m);
        var email = Norm(m.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user?.ResetCodeHash is null || user.ResetExpires < DateTime.UtcNow || user.ResetAttempts >= 5)
        {
            ModelState.AddModelError("", "Kod geçersiz veya süresi dolmuş. Yeni kod isteyin.");
            return View(m);
        }
        user.ResetAttempts++;
        if (!BCrypt.Net.BCrypt.Verify(m.Code, user.ResetCodeHash))
        {
            await db.SaveChangesAsync();
            ModelState.AddModelError(nameof(m.Code), "Doğrulama kodu hatalı.");
            return View(m);
        }
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(m.Password);
        user.ResetCodeHash = null;
        user.ResetExpires = null;
        user.ResetAttempts = 0;
        user.EmailVerified = true;
        await db.SaveChangesAsync();
        await SignInUserAsync(user);
        TempData["Success"] = "Şifreniz güncellendi.";
        return RedirectToAction("Index", "Reservations");
    }

    [HttpGet("/hesabim"), Authorize]
    public async Task<IActionResult> Profile()
    {
        if (CurrentUserId is not { } uid) return RedirectToAction(nameof(Login));
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == uid);
        if (user is null) return RedirectToAction(nameof(Logout));
        var favDishes = await db.Favorites.AsNoTracking()
            .Include(f => f.Dish!).ThenInclude(d => d.CategoryNav)
            .Where(f => f.UserId == uid && f.Dish != null)
            .Select(f => f.Dish!)
            .ToListAsync();

        return View(new ProfileViewModel
        {
            Name = user.Name,
            Email = user.Email,
            Phone = user.Phone,
            Role = user.Role,
            ReservationCount = await db.Reservations.CountAsync(r => r.UserId == uid),
            ReviewCount = await db.Reviews.CountAsync(r => r.UserId == uid),
            FavoriteDishes = favDishes
        });
    }

    [HttpPost("/hesabim"), Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel m)
    {
        if (CurrentUserId is not { } uid) return RedirectToAction(nameof(Login));
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == uid);
        if (user is null) return NotFound();

        if (string.IsNullOrWhiteSpace(m.NewPassword)) ModelState.Remove(nameof(m.NewPassword));
        if (!ModelState.IsValid)
        {
            m.Email = user.Email;
            m.Role = user.Role;
            m.ReservationCount = await db.Reservations.CountAsync(r => r.UserId == uid);
            m.ReviewCount = await db.Reviews.CountAsync(r => r.UserId == uid);
            m.FavoriteDishes = await db.Favorites.AsNoTracking()
                .Include(f => f.Dish!).ThenInclude(d => d.CategoryNav)
                .Where(f => f.UserId == uid && f.Dish != null).Select(f => f.Dish!).ToListAsync();
            return View(m);
        }

        user.Name = m.Name.Trim();
        user.Phone = m.Phone?.Trim();
        if (!string.IsNullOrWhiteSpace(m.NewPassword))
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(m.NewPassword);

        await db.SaveChangesAsync();
        await SignInUserAsync(user);
        TempData["Success"] = "Profil bilgileriniz güncellendi.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost("/hesabim/sil"), Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAccount()
    {
        if (CurrentUserId is not { } uid) return RedirectToAction(nameof(Login));
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == uid);
        if (user is not null)
        {
            // Aktif rezervasyonların slotlarını tekrar boşalt
            var resList = await db.Reservations.Where(r => r.UserId == uid && r.Status != "İptal").ToListAsync();
            foreach (var r in resList)
            {
                var slot = await db.ReservationSlots.FirstOrDefaultAsync(s => s.DayId == r.DayId && s.HourId == r.HourId && s.TableId == r.TableId);
                if (slot is not null) slot.IsFull = false;
            }
            db.Users.Remove(user);
            await db.SaveChangesAsync();
        }
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Hesabınız silindi.";
        return RedirectToAction("Index", "Home");
    }

    private async Task<IActionResult> SocialCookieSignInAsync(string email, string name)
    {
        email = Norm(email);
        var u = await db.Users.FirstOrDefaultAsync(x => x.Email == email);
        if (u is null) db.Users.Add(u = new User { Email = email, Name = name, Role = "User" });
        else if (!u.EmailVerified) u.PasswordHash = null;
        u.EmailVerified = true;
        await db.SaveChangesAsync();
        await SignInUserAsync(u);
        return Ok(new { redirect = "/rezervasyon" });
    }

    [HttpPost("/auth/google"), EnableRateLimiting("auth")]
    public async Task<IActionResult> GoogleLogin([FromBody] ApiSocialDto r)
    {
        var clientId = cfg["Google:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId)) return BadRequest(new { message = "Google girişi yapılandırılmamış." });
        try
        {
            var p = await GoogleJsonWebSignature.ValidateAsync(r.IdToken, new() { Audience = [clientId] });
            return p.EmailVerified ? await SocialCookieSignInAsync(p.Email, p.Name ?? p.Email) : BadRequest(new { message = "Google e-postası doğrulanmamış." });
        }
        catch (InvalidJwtException) { return BadRequest(new { message = "Google girişi doğrulanamadı." }); }
    }

    [HttpPost("/auth/apple"), EnableRateLimiting("auth")]
    public async Task<IActionResult> AppleLogin([FromBody] ApiSocialDto r)
    {
        var clientId = cfg["Apple:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId)) return BadRequest(new { message = "Apple girişi yapılandırılmamış." });
        try
        {
            var oidc = await AppleOidc.GetConfigurationAsync(default);
            var p = new JwtSecurityTokenHandler { MapInboundClaims = false }.ValidateToken(r.IdToken, new TokenValidationParameters
            {
                ValidIssuer = "https://appleid.apple.com", ValidAudience = clientId, IssuerSigningKeys = oidc.SigningKeys
            }, out _);
            var email = p.FindFirstValue("email");
            return email is null || !string.Equals(p.FindFirstValue("email_verified"), "true", StringComparison.OrdinalIgnoreCase)
                ? BadRequest(new { message = "Apple e-postası alınamadı." })
                : await SocialCookieSignInAsync(email, r.Name ?? email.Split('@')[0]);
        }
        catch (SecurityTokenException) { return BadRequest(new { message = "Apple girişi doğrulanamadı." }); }
    }
}
