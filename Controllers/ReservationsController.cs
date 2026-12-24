using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restoran.Mvc.Data;
using Restoran.Mvc.Models;
using Restoran.Mvc.Services;

namespace Restoran.Mvc.Controllers;

public class ReservationsController(AppDbContext db, SlotService slots) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // HERKESE AÇIK CANLI SAAT BAŞI DOLULUK SORGUSU (Frontend grid buradan beslenir!)
    [HttpGet("/rezervasyon/musaitlik")]
    public async Task<IActionResult> Availability(DateOnly tarih, int kisi = 2, int? haricId = null)
    {
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new { message = "Geçmiş bir tarih seçilemez." });
        var data = await slots.GetDayAvailabilityAsync(tarih, kisi, haricId);
        return Ok(data);
    }

    // READ (Herkes doluluğu görebilir; giriş yapanlar rezervasyon oluşturur & listeler)
    [HttpGet("/rezervasyon")]
    public async Task<IActionResult> Index(DateOnly? tarih = null)
    {
        var defaultDate = tarih ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        if (defaultDate.DayOfWeek == DayOfWeek.Monday) defaultDate = defaultDate.AddDays(1);

        var availability = await slots.GetDayAvailabilityAsync(defaultDate, 2);
        var myList = new List<Reservation>();
        if (User.Identity?.IsAuthenticated == true)
        {
            var uid = CurrentUserId;
            myList = await db.Reservations.AsNoTracking()
                .Include(r => r.Day).Include(r => r.Hour).Include(r => r.Table)
                .Where(r => r.UserId == uid)
                .OrderByDescending(r => r.Day!.Date).ThenByDescending(r => r.Hour!.Time)
                .ToListAsync();
        }

        ViewBag.Availability = availability;
        ViewBag.Reservations = myList;
        return View(new ReservationFormViewModel { Date = defaultDate, Guests = 2 });
    }

    // CREATE
    [HttpPost("/rezervasyon/olustur"), Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReservationFormViewModel m)
    {
        var uid = CurrentUserId;
        var day = await slots.EnsureDayAndSlotsAsync(m.Date);
        var hour = await db.Hours.FirstOrDefaultAsync(h => h.Id == m.HourId && h.IsActive);

        if (!day.IsOpen) ModelState.AddModelError("", day.Note ?? "Seçilen gün restoranımız kapalıdır.");
        if (hour is null) ModelState.AddModelError(nameof(m.HourId), "Geçerli bir saat dilimi seçin.");
        else if (m.Date.ToDateTime(hour.Time) <= DateTime.Now) ModelState.AddModelError("", "Geçmiş bir saat seçilemez.");

        DiningTable? chosenTable = null;
        if (ModelState.IsValid && hour is not null)
        {
            var avail = await slots.GetDayAvailabilityAsync(m.Date, m.Guests);
            var hInfo = avail.Hours.FirstOrDefault(h => h.HourId == hour.Id);
            if (hInfo is null || hInfo.IsFull)
            {
                ModelState.AddModelError("", $"{m.Date:dd.MM.yyyy} {hour.Label} saati {m.Guests} kişi için DOLUDUR. Lütfen başka bir saat seçin.");
            }
            else if (m.TableId.HasValue)
            {
                var t = hInfo.Tables.FirstOrDefault(x => x.TableId == m.TableId.Value);
                if (t is null || t.IsFull || t.Capacity < m.Guests)
                    ModelState.AddModelError(nameof(m.TableId), "Seçilen masa dolu veya kapasitesi yetersiz.");
                else
                    chosenTable = await db.Tables.FirstAsync(x => x.Id == t.TableId);
            }
            else
            {
                // En küçük uygun boş masayı otomatik ata
                var auto = hInfo.Tables.Where(x => !x.IsFull && x.Capacity >= m.Guests).OrderBy(x => x.Capacity).FirstOrDefault();
                if (auto is not null) chosenTable = await db.Tables.FirstAsync(x => x.Id == auto.TableId);
            }
        }

        if (!ModelState.IsValid || chosenTable is null || hour is null)
        {
            ViewBag.Availability = await slots.GetDayAvailabilityAsync(m.Date, m.Guests);
            ViewBag.Reservations = await db.Reservations.AsNoTracking()
                .Include(r => r.Day).Include(r => r.Hour).Include(r => r.Table)
                .Where(r => r.UserId == uid)
                .OrderByDescending(r => r.Day!.Date).ThenByDescending(r => r.Hour!.Time).ToListAsync();
            return View("Index", m);
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        db.Reservations.Add(new Reservation
        {
            UserId = uid, DayId = day.Id, HourId = hour.Id, TableId = chosenTable.Id,
            Guests = m.Guests, Notes = m.Notes?.Trim(), Status = "Beklemede"
        });
        await slots.SetSlotFullAsync(day.Id, hour.Id, chosenTable.Id, true);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["Success"] = $"{m.Date:dd.MM.yyyy} · {hour.Label} ({chosenTable.TableNo} — {chosenTable.Location}) için {m.Guests} kişilik rezervasyonunuz oluşturuldu.";
        return RedirectToAction(nameof(Index), new { tarih = m.Date.ToString("yyyy-MM-dd") });
    }

    // UPDATE (Form)
    [HttpGet("/rezervasyon/duzenle/{id:int}"), Authorize]
    public async Task<IActionResult> Edit(int id)
    {
        var uid = CurrentUserId;
        var r = await db.Reservations.AsNoTracking().Include(x => x.Day).FirstOrDefaultAsync(x => x.Id == id && x.UserId == uid);
        if (r is null || r.Day is null) return NotFound();

        ViewBag.Availability = await slots.GetDayAvailabilityAsync(r.Day.Date, r.Guests, r.Id);
        return View(new ReservationFormViewModel
        {
            Id = r.Id, Date = r.Day.Date, HourId = r.HourId, TableId = r.TableId,
            Guests = r.Guests, Notes = r.Notes, Status = r.Status
        });
    }

    // UPDATE (Kaydet)
    [HttpPost("/rezervasyon/duzenle/{id:int}"), Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ReservationFormViewModel m)
    {
        var uid = CurrentUserId;
        var r = await db.Reservations.FirstOrDefaultAsync(x => x.Id == id && x.UserId == uid);
        if (r is null) return NotFound();

        var newDay = await slots.EnsureDayAndSlotsAsync(m.Date);
        var newHour = await db.Hours.FirstOrDefaultAsync(h => h.Id == m.HourId && h.IsActive);
        if (!newDay.IsOpen) ModelState.AddModelError("", newDay.Note ?? "Seçilen gün restoranımız kapalıdır.");
        if (newHour is null) ModelState.AddModelError(nameof(m.HourId), "Saat seçiniz.");
        else if (m.Date.ToDateTime(newHour.Time) <= DateTime.Now) ModelState.AddModelError("", "Geçmiş bir saat seçilemez.");

        DiningTable? chosenTable = null;
        if (ModelState.IsValid && newHour is not null)
        {
            var avail = await slots.GetDayAvailabilityAsync(m.Date, m.Guests, id);
            var hInfo = avail.Hours.FirstOrDefault(h => h.HourId == newHour.Id);
            if (hInfo is null || hInfo.IsFull)
                ModelState.AddModelError("", "Seçilen saatte uygun masa bulunmuyor (DOLU).");
            else if (m.TableId.HasValue)
            {
                var t = hInfo.Tables.FirstOrDefault(x => x.TableId == m.TableId.Value);
                if (t is not null && !t.IsFull && t.Capacity >= m.Guests)
                    chosenTable = await db.Tables.FirstAsync(x => x.Id == t.TableId);
                else
                    ModelState.AddModelError(nameof(m.TableId), "Seçilen masa dolu veya kapasitesi yetersiz.");
            }
            else
            {
                var auto = hInfo.Tables.Where(x => !x.IsFull && x.Capacity >= m.Guests).OrderBy(x => x.Capacity).FirstOrDefault();
                if (auto is not null) chosenTable = await db.Tables.FirstAsync(x => x.Id == auto.TableId);
            }
        }

        if (!ModelState.IsValid || chosenTable is null || newHour is null)
        {
            ViewBag.Availability = await slots.GetDayAvailabilityAsync(m.Date, m.Guests, id);
            return View(m);
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        await slots.SetSlotFullAsync(r.DayId, r.HourId, r.TableId, false); // Eski slotu boşalt
        r.DayId = newDay.Id; r.HourId = newHour.Id; r.TableId = chosenTable.Id;
        r.Guests = m.Guests; r.Notes = m.Notes?.Trim();
        await slots.SetSlotFullAsync(newDay.Id, newHour.Id, chosenTable.Id, true); // Yeni slotu doldur
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["Success"] = "Rezervasyonunuz ve masa slotunuz güncellendi.";
        return RedirectToAction(nameof(Index), new { tarih = m.Date.ToString("yyyy-MM-dd") });
    }

    // DELETE (Slotu da tekrar boşaltır!)
    [HttpPost("/rezervasyon/iptal/{id:int}"), Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var uid = CurrentUserId;
        var r = await db.Reservations.FirstOrDefaultAsync(x => x.Id == id && x.UserId == uid);
        if (r is null)
        {
            TempData["Error"] = "Rezervasyon bulunamadı.";
            return RedirectToAction(nameof(Index));
        }
        await using var tx = await db.Database.BeginTransactionAsync();
        await slots.SetSlotFullAsync(r.DayId, r.HourId, r.TableId, false);
        db.Reservations.Remove(r);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["Success"] = "Rezervasyon iptal edildi ve saat slotu tekrar açıldı.";
        return RedirectToAction(nameof(Index));
    }
}
