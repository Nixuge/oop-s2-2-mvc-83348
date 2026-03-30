namespace FoodInspectionTracker.MVC.Controllers;

using FoodInspectionTracker.MVC.Data;
using FoodInspectionTracker.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

[Authorize]
public class FollowUpsController : Controller
{
    private readonly AppDbContext _db;

    public FollowUpsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string statusFilter) {
        
        IQueryable<FollowUp> query = _db.FollowUps
            .Include(f => f.Inspection)
            .ThenInclude(i => i.Premises);

        if (!string.IsNullOrEmpty(statusFilter) && Enum.TryParse<FollowUpStatus>(statusFilter, out var parsedStatus)) {
            query = query.Where(f => f.Status == parsedStatus);
        }

        query = query.OrderBy(f => f.DueDate);

        ViewBag.Statuses = new SelectList(Enum.GetValues(typeof(FollowUpStatus)).Cast<FollowUpStatus>().Select(s => s.ToString()).ToList());
        
        return View(await query.ToListAsync());
    }

    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> Create() {
        var inspections = await _db.Inspections.Include(i => i.Premises).ToListAsync();
        var selectList = inspections.Select(i => new {
            Id = i.Id,
            DisplayText = $"{i.Premises?.Name} - {i.InspectionDate.ToShortDateString()}"
        });

        ViewBag.InspectionId = new SelectList(selectList, "Id", "DisplayText");
        return View(new FollowUp { DueDate = DateTime.Today.AddDays(14), Status = FollowUpStatus.Open });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> Create(FollowUp followUp) {
        if (ModelState.IsValid) {
            _db.FollowUps.Add(followUp);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        
        return View(followUp);
    }

    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> Edit(int? id) {
        if (id == null) return NotFound();

        var followUp = await _db.FollowUps.FindAsync(id);
        if (followUp == null) return NotFound();

        var inspections = await _db.Inspections.Include(i => i.Premises).ToListAsync();
        var selectList = inspections.Select(i => new { Id = i.Id, DisplayText = $"{i.Premises?.Name} - {i.InspectionDate.ToShortDateString()}" });
        ViewBag.InspectionId = new SelectList(selectList, "Id", "DisplayText", followUp.InspectionId);
        
        return View(followUp);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> Edit(int id, FollowUp followUp) {
        if (id != followUp.Id) return NotFound();

        if (ModelState.IsValid) {
            try {
                if (followUp.Status == FollowUpStatus.Closed && followUp.ClosedDate == null) {
                    followUp.ClosedDate = DateTime.Today;
                } else if (followUp.Status == FollowUpStatus.Open) {
                    followUp.ClosedDate = null;
                }

                _db.Update(followUp);
                await _db.SaveChangesAsync();
            } catch (DbUpdateException) { }

            return RedirectToAction(nameof(Index));
        }
        return View(followUp);
    }
}