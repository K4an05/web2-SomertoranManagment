using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Restoran.Mvc.Data;
using Restoran.Mvc.Hubs;
using Restoran.Mvc.Models;
using Restoran.Mvc.Services;

namespace Restoran.Mvc.Controllers;

[Authorize(Roles = "Admin")]
[Route("yonetim")]
public class AdminController(AppDbContext db, IWebHostEnvironment env, SlotService slots, IHubContext<ReviewHub> hub) : Controller
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private static readonly string[] AllowedStatuses = ["Beklemede", "Onaylandı", "Tamamlandı", "İptal"];

    private async Task<string?> SaveUploadedImageAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0) return null;
        if (file.Length > 5 * 1024 * 1024) throw new InvalidOperationException("Görsel en fazla 5 MB olabilir.");
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext)) throw new InvalidOperationException("Yalnızca JPG, PNG veya WEBP yüklenebilir.");
        var dir = Path.Combine(env.WebRootPath, "images", "uploads");
        Directory.CreateDirectory(dir);
        var fileName = $"{Guid.NewGuid():N}{ext}";
        await using var fs = System.IO.File.Create(Path.Combine(dir, fileName));
        await file.CopyToAsync(fs);
        return $"/images/uploads/{fileName}";
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var vm = new AdminDashboardViewModel(
            DishCount: await db.Dishes.CountAsync(),
            ReservationCount: await db.Reservations.CountAsync(),
            PendingReservationCount: await db.Reservations.CountAsync(r => r.Status == "Beklemede"),
            ReviewCount: await db.Reviews.CountAsync(),
            UserCount: await db.Users.CountAsync(),
            UnreadMessagesCount: await db.ContactMessages.CountAsync(m => !m.IsRead),
            TableCount: await db.Tables.CountAsync(t => t.IsActive),
            CampaignCount: await db.Campaigns.CountAsync(c => c.IsActive),
            UpcomingReservations: await db.Reservations.AsNoTracking()
                .Include(r => r.User).Include(r => r.Day).Include(r => r.Hour).Include(r => r.Table)
                .OrderByDescending(r => r.Day!.Date).ThenByDescending(r => r.Hour!.Time)
                .Take(6).ToListAsync(),
            RecentReviews: await db.Reviews.AsNoTracking()
                .Include(r => r.User).Include(r => r.Dish)
                .OrderByDescending(r => r.CreatedAt)
                .Take(5).ToListAsync());
        return View(vm);
    }

    // ===== YEMEKLER CRUD =====
    [HttpGet("yemekler")]
    public async Task<IActionResult> Dishes()
    {
        var list = await db.Dishes.AsNoTracking().Include(d => d.CategoryNav).OrderBy(d => d.CategoryNav!.SortOrder).ThenBy(d => d.Id).ToListAsync();
        return View(list);
    }

    [HttpGet("yemekler/yeni")]
    public async Task<IActionResult> CreateDish()
    {
        ViewBag.Categories = await db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();
        return View("DishForm", new DishFormViewModel());
    }

    [HttpPost("yemekler/yeni"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDish(DishFormViewModel m)
    {
        ViewBag.Categories = await db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();
        if (!ModelState.IsValid) return View("DishForm", m);
        var slug = SlugHelper.ToSlug(string.IsNullOrWhiteSpace(m.Slug) ? m.Name : m.Slug);
        if (await db.Dishes.AnyAsync(d => d.Slug == slug))
        {
            ModelState.AddModelError(nameof(m.Slug), $"'{slug}' zaten kullanılıyor.");
            return View("DishForm", m);
        }
        string? imageUrl = m.ImageUrl?.Trim();
        try { imageUrl = await SaveUploadedImageAsync(m.ImageFile) ?? imageUrl; }
        catch (InvalidOperationException ex) { ModelState.AddModelError(nameof(m.ImageFile), ex.Message); return View("DishForm", m); }

        var dish = new Dish
        {
            CategoryId = m.CategoryId, Slug = slug, Name = m.Name.Trim(),
            Price = m.Price, Minutes = m.Minutes, Info = m.Info.Trim(), Steps = m.Steps.Trim(),
            ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl,
            IsFeatured = m.IsFeatured, IsActive = m.IsActive
        };
        db.Dishes.Add(dish);
        await db.SaveChangesAsync();
        await slots.SyncDishIngredientsAsync(dish.Id, m.Ingredients);
        TempData["Success"] = $"'{dish.Name}' ve malzemeleri eklendi.";
        return RedirectToAction(nameof(Dishes));
    }

    [HttpGet("yemekler/duzenle/{id:int}")]
    public async Task<IActionResult> EditDish(int id)
    {
        var d = await db.Dishes.AsNoTracking().Include(x => x.DishIngredients).ThenInclude(di => di.Ingredient).FirstOrDefaultAsync(x => x.Id == id);
        if (d is null) return NotFound();
        ViewBag.Categories = await db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();
        var ingLines = string.Join('\n', d.DishIngredients
            .Where(di => di.Ingredient is not null)
            .Select(di => string.IsNullOrWhiteSpace(di.Amount) ? di.Ingredient!.Name : $"{di.Ingredient!.Name} | {di.Amount}"));

        return View("DishForm", new DishFormViewModel
        {
            Id = d.Id, CategoryId = d.CategoryId, Slug = d.Slug, Name = d.Name,
            Price = d.Price, Minutes = d.Minutes, Info = d.Info, Steps = d.Steps,
            Ingredients = ingLines, ImageUrl = d.ImageUrl, IsFeatured = d.IsFeatured, IsActive = d.IsActive
        });
    }

    [HttpPost("yemekler/duzenle/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditDish(int id, DishFormViewModel m)
    {
        var d = await db.Dishes.FirstOrDefaultAsync(x => x.Id == id);
        if (d is null) return NotFound();
        ViewBag.Categories = await db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();
        if (!ModelState.IsValid) return View("DishForm", m);

        var slug = SlugHelper.ToSlug(string.IsNullOrWhiteSpace(m.Slug) ? m.Name : m.Slug);
        if (slug != d.Slug && await db.Dishes.AnyAsync(x => x.Slug == slug && x.Id != id))
        {
            ModelState.AddModelError(nameof(m.Slug), $"'{slug}' başka yemekte kullanılıyor.");
            return View("DishForm", m);
        }
        string? imageUrl = m.ImageUrl?.Trim();
        try { imageUrl = await SaveUploadedImageAsync(m.ImageFile) ?? imageUrl; }
        catch (InvalidOperationException ex) { ModelState.AddModelError(nameof(m.ImageFile), ex.Message); return View("DishForm", m); }

        d.CategoryId = m.CategoryId; d.Slug = slug; d.Name = m.Name.Trim();
        d.Price = m.Price; d.Minutes = m.Minutes; d.Info = m.Info.Trim(); d.Steps = m.Steps.Trim();
        d.ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl;
        d.IsFeatured = m.IsFeatured; d.IsActive = m.IsActive;
        await db.SaveChangesAsync();
        await slots.SyncDishIngredientsAsync(d.Id, m.Ingredients);
        TempData["Success"] = $"'{d.Name}' güncellendi.";
        return RedirectToAction(nameof(Dishes));
    }

    [HttpPost("yemekler/sil/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDish(int id)
    {
        var d = await db.Dishes.FirstOrDefaultAsync(x => x.Id == id);
        if (d is null) return NotFound();
        db.Dishes.Remove(d);
        await db.SaveChangesAsync();
        TempData["Success"] = $"'{d.Name}' silindi.";
        return RedirectToAction(nameof(Dishes));
    }

    // ===== REZERVASYON YÖNETİMİ =====
    [HttpGet("rezervasyonlar")]
    public async Task<IActionResult> Reservations(string? durum = null)
    {
        var q = db.Reservations.AsNoTracking().Include(r => r.User).Include(r => r.Day).Include(r => r.Hour).Include(r => r.Table).AsQueryable();
        if (!string.IsNullOrWhiteSpace(durum) && AllowedStatuses.Contains(durum)) q = q.Where(r => r.Status == durum);
        ViewBag.FilterStatus = durum ?? "Tümü";
        ViewBag.Statuses = AllowedStatuses;
        return View(await q.OrderByDescending(r => r.Day!.Date).ThenByDescending(r => r.Hour!.Time).ToListAsync());
    }

    [HttpPost("rezervasyonlar/durum/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateReservationStatus(int id, string status)
    {
        if (!AllowedStatuses.Contains(status)) return BadRequest();
        var r = await db.Reservations.FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        r.Status = status;
        // İptal edildiyse slotu boşalt, tekrar aktif edildiyse dolu işaretle
        await slots.SetSlotFullAsync(r.DayId, r.HourId, r.TableId, status != "İptal");
        await db.SaveChangesAsync();
        TempData["Success"] = $"Rezervasyon #{id} durumu '{status}' oldu.";
        return RedirectToAction(nameof(Reservations));
    }

    [HttpPost("rezervasyonlar/sil/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReservation(int id)
    {
        var r = await db.Reservations.FirstOrDefaultAsync(x => x.Id == id);
        if (r is not null)
        {
            await slots.SetSlotFullAsync(r.DayId, r.HourId, r.TableId, false);
            db.Reservations.Remove(r);
            await db.SaveChangesAsync();
        }
        TempData["Success"] = "Rezervasyon silindi ve slot boşaltıldı.";
        return RedirectToAction(nameof(Reservations));
    }

    // ===== YORUMLAR =====
    [HttpGet("yorumlar")]
    public async Task<IActionResult> Reviews() =>
        View(await db.Reviews.AsNoTracking().Include(r => r.User).Include(r => r.Dish).OrderByDescending(r => r.CreatedAt).ToListAsync());

    [HttpPost("yorumlar/sil/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReview(int id)
    {
        var r = await db.Reviews.Include(x => x.Dish).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        var slug = r.Dish?.Slug ?? "";
        db.Reviews.Remove(r);
        await db.SaveChangesAsync();
        if (!string.IsNullOrEmpty(slug)) await hub.Clients.Group(slug).SendAsync("changed");
        TempData["Success"] = "Yorum silindi.";
        return RedirectToAction(nameof(Reviews));
    }

    // ===== KULLANICILAR =====
    [HttpGet("kullanicilar")]
    public async Task<IActionResult> Users() =>
        View(await db.Users.AsNoTracking().OrderByDescending(u => u.Role == "Admin").ThenBy(u => u.Name).ToListAsync());

    [HttpPost("kullanicilar/rol/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserRole(int id)
    {
        var u = await db.Users.FirstOrDefaultAsync(x => x.Id == id);
        if (u is null) return NotFound();
        u.Role = u.Role == "Admin" ? "User" : "Admin";
        await db.SaveChangesAsync();
        TempData["Success"] = $"{u.Name} rolü '{u.Role}' olarak güncellendi.";
        return RedirectToAction(nameof(Users));
    }

    // ===== KAMPANYALAR =====
    [HttpGet("kampanyalar")]
    public async Task<IActionResult> Campaigns() =>
        View(await db.Campaigns.AsNoTracking().OrderByDescending(c => c.StartDate).ToListAsync());

    [HttpPost("kampanyalar/ekle"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCampaign(CampaignFormViewModel m)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Kampanya bilgilerini kontrol edin."; return RedirectToAction(nameof(Campaigns)); }
        db.Campaigns.Add(new Campaign
        {
            Title = m.Title.Trim(), Description = m.Description.Trim(),
            ImageUrl = m.ImageUrl?.Trim(), DiscountPercent = m.DiscountPercent,
            StartDate = m.StartDate, EndDate = m.EndDate, IsActive = m.IsActive
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "Kampanya eklendi.";
        return RedirectToAction(nameof(Campaigns));
    }

    [HttpPost("kampanyalar/sil/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCampaign(int id)
    {
        await db.Campaigns.Where(c => c.Id == id).ExecuteDeleteAsync();
        TempData["Success"] = "Kampanya silindi.";
        return RedirectToAction(nameof(Campaigns));
    }

    // ===== İLETİŞİM MESAJLARI =====
    [HttpGet("mesajlar")]
    public async Task<IActionResult> Messages() =>
        View(await db.ContactMessages.AsNoTracking().OrderBy(m => m.IsRead).ThenByDescending(m => m.CreatedAt).ToListAsync());

    [HttpPost("mesajlar/okundu/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkMessageRead(int id)
    {
        var m = await db.ContactMessages.FirstOrDefaultAsync(x => x.Id == id);
        if (m is not null) { m.IsRead = true; await db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Messages));
    }

    [HttpPost("mesajlar/sil/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMessage(int id)
    {
        await db.ContactMessages.Where(x => x.Id == id).ExecuteDeleteAsync();
        TempData["Success"] = "Mesaj silindi.";
        return RedirectToAction(nameof(Messages));
    }
}
