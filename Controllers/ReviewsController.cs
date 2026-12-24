using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Restoran.Mvc.Data;
using Restoran.Mvc.Hubs;
using Restoran.Mvc.Models;

namespace Restoran.Mvc.Controllers;

[Authorize]
public class ReviewsController(AppDbContext db, IHubContext<ReviewHub> hub) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("/yorumlar/kaydet"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int dishId, int rating, string comment)
    {
        var dish = await db.Dishes.AsNoTracking().FirstOrDefaultAsync(d => d.Id == dishId);
        if (dish is null)
        {
            TempData["Error"] = "Yemek bulunamadı.";
            return RedirectToAction("Index", "Menu");
        }
        var text = comment?.Trim() ?? "";
        if (rating is < 1 or > 5 || text.Length is < 2 or > 500)
        {
            TempData["Error"] = "Lütfen 1-5 arası puan ve 2-500 karakter arası yorum girin.";
            return RedirectToAction("Details", "Menu", new { slug = dish.Slug });
        }

        var uid = CurrentUserId;
        var review = await db.Reviews.FirstOrDefaultAsync(r => r.UserId == uid && r.DishId == dish.Id);
        var isNew = review is null;
        if (review is null)
            db.Reviews.Add(review = new Review { UserId = uid, DishId = dish.Id });

        review.Rating = rating;
        review.Comment = text;
        review.CreatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await hub.Clients.Group(dish.Slug).SendAsync("changed");
        TempData["Success"] = isNew ? "Yorumunuz paylaşıldı." : "Yorumunuz güncellendi.";
        return RedirectToAction("Details", "Menu", new { slug = dish.Slug });
    }

    [HttpPost("/yorumlar/sil/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var uid = CurrentUserId;
        var isAdmin = User.IsInRole("Admin");
        var review = await db.Reviews.Include(r => r.Dish).FirstOrDefaultAsync(r => r.Id == id);
        if (review is null) return NotFound();
        if (review.UserId != uid && !isAdmin) return Forbid();

        var slug = review.Dish?.Slug ?? "";
        db.Reviews.Remove(review);
        await db.SaveChangesAsync();
        if (!string.IsNullOrEmpty(slug)) await hub.Clients.Group(slug).SendAsync("changed");

        TempData["Success"] = "Yorum silindi.";
        return string.IsNullOrEmpty(slug)
            ? RedirectToAction("Index", "Menu")
            : RedirectToAction("Details", "Menu", new { slug });
    }
}
