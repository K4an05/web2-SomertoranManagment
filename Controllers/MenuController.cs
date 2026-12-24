using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restoran.Mvc.Data;
using Restoran.Mvc.Models;

namespace Restoran.Mvc.Controllers;

public class MenuController(AppDbContext db) : Controller
{
    private int? CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;

    [HttpGet("/menu")]
    public async Task<IActionResult> Index(string? kategori, string? arama)
    {
        var categories = await db.Categories.AsNoTracking()
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .ToListAsync();

        var dishes = await db.Dishes.AsNoTracking()
            .Include(d => d.CategoryNav)
            .Where(d => d.IsActive)
            .OrderBy(d => d.CategoryNav!.SortOrder).ThenBy(d => d.Id)
            .ToListAsync();

        var selected = string.IsNullOrWhiteSpace(kategori) ? "tumu" : kategori.Trim();
        var q = arama?.Trim() ?? "";

        var filtered = dishes.Where(d =>
            (selected == "tumu" ||
             (d.CategoryNav?.Slug.Equals(selected, StringComparison.OrdinalIgnoreCase) ?? false) ||
             (d.CategoryNav?.Name.Equals(selected, StringComparison.OrdinalIgnoreCase) ?? false)) &&
            (string.IsNullOrEmpty(q) ||
             d.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase) ||
             d.Info.Contains(q, StringComparison.CurrentCultureIgnoreCase))).ToList();

        var ratingRows = await db.Reviews.AsNoTracking()
            .GroupBy(r => r.DishId)
            .Select(g => new { DishId = g.Key, Avg = g.Average(r => (double)r.Rating), Count = g.Count() })
            .ToListAsync();
        var ratings = ratingRows.ToDictionary(x => x.DishId, x => (x.Avg, x.Count));

        var favIds = new HashSet<int>();
        if (CurrentUserId is { } uid)
        {
            favIds = (await db.Favorites.AsNoTracking()
                .Where(f => f.UserId == uid)
                .Select(f => f.DishId)
                .ToListAsync()).ToHashSet();
        }

        return View(new MenuViewModel(filtered, categories, selected, q, ratings, favIds));
    }

    [HttpGet("/menu/{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        var dish = await db.Dishes.AsNoTracking()
            .Include(d => d.CategoryNav)
            .Include(d => d.DishIngredients)
                .ThenInclude(di => di.Ingredient)
            .FirstOrDefaultAsync(d => d.Slug == slug);
        if (dish is null) return NotFound();

        var ingredients = dish.DishIngredients
            .Where(di => di.Ingredient is not null)
            .Select(di => new IngredientDisplayItem(
                di.Ingredient!.Name,
                di.Amount,
                di.Ingredient.IsAllergen,
                di.Ingredient.AllergenType))
            .OrderBy(i => i.Name)
            .ToList();

        var reviews = await db.Reviews.AsNoTracking()
            .Include(r => r.User)
            .Where(r => r.DishId == dish.Id)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReviewItemViewModel(
                r.Id, r.UserId, r.DishId, dish.Slug, r.User != null ? r.User.Name : "Misafir", r.Rating, r.Comment, r.CreatedAt))
            .ToListAsync();

        var uid = CurrentUserId;
        var myReview = uid.HasValue ? reviews.FirstOrDefault(r => r.UserId == uid.Value) : null;
        var isFav = uid.HasValue && await db.Favorites.AnyAsync(f => f.UserId == uid.Value && f.DishId == dish.Id);
        var avg = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0;

        var related = await db.Dishes.AsNoTracking()
            .Include(d => d.CategoryNav)
            .Where(d => d.Id != dish.Id && d.IsActive)
            .OrderByDescending(d => d.CategoryId == dish.CategoryId)
            .ThenBy(d => d.Id)
            .Take(3)
            .ToListAsync();

        return View(new DishDetailViewModel(dish, ingredients, reviews, avg, myReview, isFav, related));
    }

    [HttpPost("/favori/{dishId:int}"), Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFavorite(int dishId, string? returnUrl = null)
    {
        var uid = CurrentUserId!.Value;
        var dish = await db.Dishes.AsNoTracking().FirstOrDefaultAsync(d => d.Id == dishId);
        if (dish is null) return NotFound();

        var fav = await db.Favorites.FirstOrDefaultAsync(f => f.UserId == uid && f.DishId == dishId);
        if (fav is null)
        {
            db.Favorites.Add(new Favorite { UserId = uid, DishId = dishId });
            TempData["Success"] = $"'{dish.Name}' favorilerinize eklendi.";
        }
        else
        {
            db.Favorites.Remove(fav);
            TempData["Success"] = $"'{dish.Name}' favorilerinizden çıkarıldı.";
        }
        await db.SaveChangesAsync();

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction(nameof(Details), new { slug = dish.Slug });
    }
}
