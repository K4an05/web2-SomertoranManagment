using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Restoran.Mvc.Data;
using Restoran.Mvc.Hubs;
using Restoran.Mvc.Models;
using Restoran.Mvc.Services;

namespace Restoran.Mvc.Controllers;

[ApiController]
[Route("api")]
public class ApiController(AppDbContext db, IConfiguration cfg, SlotService slots, IHubContext<ReviewHub> hub) : ControllerBase
{
    private const string BothSchemes = $"{CookieAuthenticationDefaults.AuthenticationScheme},{JwtBearerDefaults.AuthenticationScheme}";
    private static string Norm(string e) => e.Trim().ToLowerInvariant();
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);

    private object BuildTokenResponse(User u)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cfg["Jwt:Key"]!));
        var token = new JwtSecurityToken(
            claims: [new Claim("sub", u.Id.ToString()), new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()), new Claim(ClaimTypes.Name, u.Name), new Claim(ClaimTypes.Role, u.Role)],
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new { u.Id, u.Name, u.Email, u.Phone, u.Role, token = new JwtSecurityTokenHandler().WriteToken(token) };
    }

    [HttpPost("auth/register"), EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(ApiRegisterDto r)
    {
        var email = Norm(r.Email);
        if (string.IsNullOrWhiteSpace(r.Name) || r.Password.Length < 8 || !email.Contains('@'))
            return BadRequest(new { message = "Ad, geçerli gmail/e-posta ve en az 8 karakterlik şifre girin." });
        if (await db.Users.AnyAsync(u => u.Email == email)) return Conflict(new { message = "Bu e-posta zaten kayıtlı." });
        var user = new User { Name = r.Name.Trim(), Email = email, Phone = r.Phone?.Trim(), PasswordHash = BCrypt.Net.BCrypt.HashPassword(r.Password), Role = "User" };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return Ok(BuildTokenResponse(user));
    }

    [HttpPost("auth/login"), EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(ApiLoginDto r)
    {
        var u = await db.Users.FirstOrDefaultAsync(x => x.Email == Norm(r.Email));
        if (u?.PasswordHash is not { } h || !BCrypt.Net.BCrypt.Verify(r.Password, h)) return Unauthorized(new { message = "E-posta veya şifre hatalı." });
        return Ok(BuildTokenResponse(u));
    }

    [HttpGet("dishes")]
    public async Task<IActionResult> GetDishes()
    {
        var rows = await db.Dishes.AsNoTracking()
            .Include(d => d.CategoryNav).Include(d => d.DishIngredients).ThenInclude(di => di.Ingredient)
            .OrderBy(d => d.Id).ToListAsync();
        return Ok(rows.Select(d => new
        {
            d.Id, d.Slug, d.Name, Category = d.CategoryName, d.Price, d.Minutes, d.Info, d.ImageUrl, d.IsFeatured,
            Ingredients = d.DishIngredients.Select(di => new { Name = di.Ingredient!.Name, di.Amount, di.Ingredient.IsAllergen }),
            Steps = d.StepList
        }));
    }

    [HttpGet("dishes/{slug}")]
    public async Task<IActionResult> GetDish(string slug)
    {
        var d = await db.Dishes.AsNoTracking()
            .Include(x => x.CategoryNav).Include(x => x.DishIngredients).ThenInclude(di => di.Ingredient)
            .FirstOrDefaultAsync(x => x.Slug == slug);
        if (d is null) return NotFound();
        return Ok(new
        {
            d.Id, d.Slug, d.Name, Category = d.CategoryName, d.Price, d.Minutes, d.Info, d.ImageUrl, d.IsFeatured,
            Ingredients = d.DishIngredients.Select(di => new { Name = di.Ingredient!.Name, di.Amount, di.Ingredient.IsAllergen }),
            Steps = d.StepList
        });
    }

    [HttpGet("reservations/availability")]
    public async Task<IActionResult> GetAvailability(DateOnly date, int guests = 2) =>
        Ok(await slots.GetDayAvailabilityAsync(date, guests));

    [HttpGet("reservations"), Authorize(AuthenticationSchemes = BothSchemes)]
    public async Task<IActionResult> GetReservations()
    {
        var uid = CurrentUserId;
        var isAdmin = User.IsInRole("Admin");
        var list = await db.Reservations.AsNoTracking()
            .Include(r => r.Day).Include(r => r.Hour).Include(r => r.Table)
            .Where(r => isAdmin || r.UserId == uid)
            .Select(r => new { r.Id, Date = r.Day!.Date, Hour = r.Hour!.Label, Table = r.Table!.TableNo, r.Guests, r.Status, r.Notes })
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost("reservations"), Authorize(AuthenticationSchemes = BothSchemes)]
    public async Task<IActionResult> CreateReservation(ApiReservationDto b)
    {
        var uid = CurrentUserId;
        var avail = await slots.GetDayAvailabilityAsync(b.Date, b.Guests);
        if (!avail.IsOpen) return BadRequest(new { message = avail.Note ?? "Restoran kapalı." });
        var h = avail.Hours.FirstOrDefault(x => x.HourId == b.HourId);
        if (h is null || h.IsFull) return Conflict(new { message = "Bu saat doludur." });
        var table = b.TableId.HasValue
            ? h.Tables.FirstOrDefault(t => t.TableId == b.TableId.Value && !t.IsFull && t.Capacity >= b.Guests)
            : h.Tables.Where(t => !t.IsFull && t.Capacity >= b.Guests).OrderBy(t => t.Capacity).FirstOrDefault();
        if (table is null) return Conflict(new { message = "Uygun masa yok." });

        var r = new Reservation { UserId = uid, DayId = avail.DayId, HourId = b.HourId, TableId = table.TableId, Guests = b.Guests, Notes = b.Notes, Status = "Beklemede" };
        db.Reservations.Add(r);
        await slots.SetSlotFullAsync(avail.DayId, b.HourId, table.TableId, true);
        await db.SaveChangesAsync();
        return Created($"/api/reservations/{r.Id}", new { r.Id, Date = b.Date, Hour = h.Label, Table = table.TableNo, r.Guests, r.Status });
    }

    [HttpDelete("reservations/{id:int}"), Authorize(AuthenticationSchemes = BothSchemes)]
    public async Task<IActionResult> DeleteReservation(int id)
    {
        var uid = CurrentUserId;
        var isAdmin = User.IsInRole("Admin");
        var r = await db.Reservations.FirstOrDefaultAsync(x => x.Id == id && (isAdmin || x.UserId == uid));
        if (r is null) return NotFound();
        await slots.SetSlotFullAsync(r.DayId, r.HourId, r.TableId, false);
        db.Reservations.Remove(r);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("dishes/{slug}/reviews")]
    public async Task<IActionResult> GetReviews(string slug)
    {
        var dish = await db.Dishes.AsNoTracking().FirstOrDefaultAsync(d => d.Slug == slug);
        if (dish is null) return NotFound();
        return Ok(await db.Reviews.AsNoTracking().Include(r => r.User)
            .Where(r => r.DishId == dish.Id)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new { r.Id, UserName = r.User!.Name, r.Rating, r.Comment, r.CreatedAt })
            .ToListAsync());
    }

    [HttpPost("dishes/{slug}/reviews"), Authorize(AuthenticationSchemes = BothSchemes)]
    public async Task<IActionResult> SaveReview(string slug, ApiReviewDto n)
    {
        var dish = await db.Dishes.FirstOrDefaultAsync(d => d.Slug == slug);
        if (dish is null) return NotFound();
        if (n.Rating is < 1 or > 5 || string.IsNullOrWhiteSpace(n.Comment)) return BadRequest(new { message = "1-5 puan ve yorum girin." });
        var uid = CurrentUserId;
        var r = await db.Reviews.FirstOrDefaultAsync(x => x.UserId == uid && x.DishId == dish.Id);
        if (r is null) db.Reviews.Add(r = new Review { UserId = uid, DishId = dish.Id });
        r.Rating = n.Rating; r.Comment = n.Comment.Trim(); r.CreatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await hub.Clients.Group(slug).SendAsync("changed");
        return Ok(new { r.Id, r.Rating, r.Comment, r.CreatedAt });
    }
}
