using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restoran.Mvc.Data;
using Restoran.Mvc.Models;

namespace Restoran.Mvc.Controllers;

public class HomeController(AppDbContext db) : Controller
{
    [HttpGet("/")]
    public async Task<IActionResult> Index()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var signature = await db.Dishes.AsNoTracking()
            .Include(d => d.CategoryNav)
            .Where(d => d.IsActive)
            .OrderByDescending(d => d.IsFeatured)
            .ThenBy(d => d.Id)
            .Take(6)
            .ToListAsync();

        var campaigns = await db.Campaigns.AsNoTracking()
            .Where(c => c.IsActive && c.EndDate >= today)
            .OrderBy(c => c.StartDate)
            .Take(3)
            .ToListAsync();

        var faqs = await db.Faqs.AsNoTracking()
            .Where(f => f.IsActive)
            .OrderBy(f => f.SortOrder)
            .ThenBy(f => f.Id)
            .ToListAsync();

        var totalDishes = await db.Dishes.CountAsync(d => d.IsActive);
        var totalTables = await db.Tables.CountAsync(t => t.IsActive);
        var reviewStats = await db.Reviews.AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new { Count = g.Count(), Avg = g.Average(r => (double)r.Rating) })
            .FirstOrDefaultAsync();

        return View(new HomeViewModel(
            signature, campaigns, faqs, totalDishes, totalTables,
            reviewStats?.Count ?? 0, reviewStats?.Avg ?? 0));
    }

    [HttpGet("/hakkimizda")]
    public IActionResult About() => View();

    [HttpGet("/iletisim")]
    public IActionResult Contact() => View(new ContactFormViewModel());

    [HttpPost("/iletisim"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(ContactFormViewModel m)
    {
        if (!ModelState.IsValid) return View(m);
        db.ContactMessages.Add(new ContactMessage
        {
            SenderName = m.SenderName.Trim(),
            Email = m.Email.Trim().ToLowerInvariant(),
            Phone = m.Phone?.Trim(),
            Subject = m.Subject.Trim(),
            Message = m.Message.Trim()
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "Mesajınız alındı. En kısa sürede size dönüş yapacağız.";
        return RedirectToAction(nameof(Contact));
    }

    [HttpGet("/erisim-engellendi")]
    public IActionResult AccessDenied() => View();

    [HttpGet("/hata")]
    public IActionResult Error() => View();
}
