using FoodInspectionTracker.Domain.Models;
using FoodInspectionTracker.MVC.Data;
using FoodInspectionTracker.MVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FoodInspectionTracker.MVC.Controllers;

[Authorize] 
public class InspectionsController : Controller
{
    private readonly AppDbContext _db;
    private readonly ILogger<InspectionsController> _logger;

    public InspectionsController(AppDbContext db, ILogger<InspectionsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IActionResult> Index(string? searchString, string? outcomeFilter, string? townFilter, RiskRating? riskRatingFilter) {
        // Base queries
        var inspectionsQuery = _db.Inspections.Include(i => i.Premises).AsQueryable();
        var followUpsQuery = _db.FollowUps.Include(f => f.Inspection).ThenInclude(i => i.Premises).AsQueryable();

        // Apply shared filters (Town and RiskRating)
        if (!string.IsNullOrEmpty(townFilter))
        {
            inspectionsQuery = inspectionsQuery.Where(i => i.Premises!.Town == townFilter);
            followUpsQuery = followUpsQuery.Where(f => f.Inspection!.Premises!.Town == townFilter);
        }

        if (riskRatingFilter.HasValue)
        {
            inspectionsQuery = inspectionsQuery.Where(i => i.Premises!.RiskRating == riskRatingFilter.Value);
            followUpsQuery = followUpsQuery.Where(f => f.Inspection!.Premises!.RiskRating == riskRatingFilter.Value);
        }

        // Stats calculation (before list-only filters)
        var now = DateTime.Now;
        var startOfMonth = new DateTime(now.Year, now.Month, 1);

        var model = new InspectionsIndexViewModel
        {
            InspectionsThisMonth = await inspectionsQuery.Where(i => i.InspectionDate >= startOfMonth).CountAsync(),
            FailedInspectionsThisMonth = await inspectionsQuery.Where(i => i.InspectionDate >= startOfMonth && i.Outcome == InspectionOutcome.Fail).CountAsync(),
            OverdueFollowUps = await followUpsQuery.Where(f => f.Status == FollowUpStatus.Open && f.DueDate < DateTime.Today).CountAsync(),
            Towns = await _db.Premises.Select(p => p.Town).Distinct().OrderBy(t => t).ToListAsync(),
            SearchString = searchString,
            OutcomeFilter = outcomeFilter,
            TownFilter = townFilter,
            RiskRatingFilter = riskRatingFilter
        };

        // Apply list-only filters
        if (!string.IsNullOrEmpty(searchString)) {
            inspectionsQuery = inspectionsQuery.Where(i => i.Premises!.Name.Contains(searchString) || i.Notes.Contains(searchString));
        }

        if (!string.IsNullOrEmpty(outcomeFilter) && Enum.TryParse<InspectionOutcome>(outcomeFilter, out var parsedOutcome)) {
            inspectionsQuery = inspectionsQuery.Where(i => i.Outcome == parsedOutcome);
        }

        model.Inspections = await inspectionsQuery
            .Include(i => i.FollowUps)
            .OrderByDescending(i => i.InspectionDate)
            .ToListAsync();

        return View(model);
    }

    public async Task<IActionResult> Details(int? id) {
        if (id == null) return NotFound();

        var inspection = await _db.Inspections
            .Include(i => i.Premises)
            .Include(i => i.FollowUps)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (inspection == null) return NotFound();

        return View(inspection);
    }

    [AllowAnonymous]
    public IActionResult ThrowError() => throw new Exception("Test crash error msg.");
    
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> Create() {
        ViewBag.PremisesId = new SelectList(await _db.Premises.OrderBy(p => p.Name).ToListAsync(), "Id", "Name");
        return View(new Inspection { InspectionDate = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> Create(Inspection inspection) {
        if (ModelState.IsValid) {
            _db.Inspections.Add(inspection);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Inspection created. PremisesId: {PremisesId}, InspectionId: {InspectionId}", 
                inspection.PremisesId, inspection.Id);
            return RedirectToAction(nameof(Index));
        }
        
        ViewBag.PremisesId = new SelectList(await _db.Premises.ToListAsync(), "Id", "Name", inspection.PremisesId);
        return View(inspection);
    }
    
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> Edit(int? id) {
        if (id == null) return NotFound();

        var inspection = await _db.Inspections.FindAsync(id);
        if (inspection == null) return NotFound();

        ViewBag.PremisesId = new SelectList(await _db.Premises.OrderBy(p => p.Name).ToListAsync(), "Id", "Name", inspection.PremisesId);
        return View(inspection);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> Edit(int id, Inspection inspection) {
        if (id != inspection.Id) return NotFound();

        if (ModelState.IsValid) {
            try {
                _db.Update(inspection);
                await _db.SaveChangesAsync();
                _logger.LogInformation("Inspection updated. PremisesId: {PremisesId}, InspectionId: {InspectionId}", 
                    inspection.PremisesId, inspection.Id);
            } catch (DbUpdateException ex) {
                _logger.LogError(ex, "Error updating inspection {InspectionId}", id);
            } 

            return RedirectToAction(nameof(Index));
        }
        
        ViewBag.PremisesId = new SelectList(await _db.Premises.ToListAsync(), "Id", "Name", inspection.PremisesId);
        return View(inspection);
    }
    
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id) {
        var item = await _db.Inspections.FindAsync(id);
        if (item == null)
            return RedirectToAction(nameof(Index));
        
        var premisesId = item.PremisesId;
        var inspectionId = item.Id;
        _db.Inspections.Remove(item);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Inspection deleted. PremisesId: {PremisesId}, InspectionId: {InspectionId}", 
            premisesId, inspectionId);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id) {
        var inspection = await _db.Inspections.FindAsync(id);
        if (inspection != null) {
            var premisesId = inspection.PremisesId;
            _db.Inspections.Remove(inspection);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Inspection deleted. PremisesId: {PremisesId}, InspectionId: {InspectionId}", 
                premisesId, id);
        }
        return RedirectToAction(nameof(Index));
    }
}