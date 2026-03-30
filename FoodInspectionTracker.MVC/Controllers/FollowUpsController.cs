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
    private readonly ILogger<FollowUpsController> _logger;

    public FollowUpsController(AppDbContext db, ILogger<FollowUpsController> logger)
    {
        _db = db;
        _logger = logger;
    }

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
            var inspection = await _db.Inspections.FindAsync(followUp.InspectionId);
            if (inspection != null && followUp.DueDate < inspection.InspectionDate) {
                _logger.LogWarning("FollowUp due date {DueDate} is before inspection date {InspectionDate} for InspectionId {InspectionId}", 
                    followUp.DueDate, inspection.InspectionDate, followUp.InspectionId);
            }

            _db.FollowUps.Add(followUp);
            await _db.SaveChangesAsync();
            _logger.LogInformation("FollowUp created. InspectionId: {InspectionId}, FollowUpId: {FollowUpId}", 
                followUp.InspectionId, followUp.Id);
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
                var inspection = await _db.Inspections.FindAsync(followUp.InspectionId);
                if (inspection != null && followUp.DueDate < inspection.InspectionDate) {
                    _logger.LogWarning("FollowUp due date {DueDate} is before inspection date {InspectionDate} for InspectionId {InspectionId}", 
                        followUp.DueDate, inspection.InspectionDate, followUp.InspectionId);
                }

                if (followUp.Status == FollowUpStatus.Closed && followUp.ClosedDate == null) {
                    followUp.ClosedDate = DateTime.Today;
                } else if (followUp.Status == FollowUpStatus.Open) {
                    followUp.ClosedDate = null;
                }

                _db.Update(followUp);
                await _db.SaveChangesAsync();
                _logger.LogInformation("FollowUp updated. InspectionId: {InspectionId}, FollowUpId: {FollowUpId}", 
                    followUp.InspectionId, followUp.Id);
            } catch (DbUpdateException ex) {
                _logger.LogError(ex, "Error updating follow-up {FollowUpId}", id);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(followUp);
    }
}