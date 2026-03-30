using FoodInspectionTracker.Domain.Models;
using FoodInspectionTracker.MVC.Data;

namespace FoodInspectionTracker.MVC.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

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

    public async Task<IActionResult> Index(string searchString, string outcomeFilter) {
        IQueryable<Inspection> query = _db.Inspections.Include(i => i.Premises);

        if (!string.IsNullOrEmpty(searchString)) {
            query = query.Where(i => i.Premises!.Name.Contains(searchString) || i.Notes.Contains(searchString));
        }
        
        await Console.Out.WriteLineAsync("outcomeFilter FUCK: " + outcomeFilter);
        
        if (!string.IsNullOrEmpty(outcomeFilter) && Enum.TryParse<InspectionOutcome>(outcomeFilter, out var parsedOutcome)) {
            query = query.Where(i => i.Outcome == parsedOutcome);
        }

        query = query.OrderByDescending(i => i.InspectionDate);

        var outcomes = Enum.GetValues(typeof(InspectionOutcome)).Cast<InspectionOutcome>().Select(o => o.ToString()).ToList();
        ViewBag.Outcomes = new SelectList(outcomes);
        ViewBag.CurrentSearch = searchString;

        return View(await query.ToListAsync());
    }
    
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
        
        _db.Inspections.Remove(item);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id) {
        var inspection = await _db.Inspections.FindAsync(id);
        if (inspection != null) {
            _db.Inspections.Remove(inspection);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}