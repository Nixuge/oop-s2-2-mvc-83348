using FoodInspectionTracker.Domain.Models;
using FoodInspectionTracker.MVC.Data;
using FoodInspectionTracker.MVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace FoodInspectionTracker.MVC.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly AppDbContext _db;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(AppDbContext db, ILogger<DashboardController> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IActionResult> Index(string? town, RiskRating? riskRating)
    {
        _logger.LogInformation("Dashboard viewed by {User}. Filters: Town={Town}, RiskRating={RiskRating}", 
            User.Identity?.Name, town, riskRating);

        var now = DateTime.Now;
        var startOfMonth = new DateTime(now.Year, now.Month, 1);

        var query = _db.Inspections.Include(i => i.Premises).AsQueryable();

        if (!string.IsNullOrEmpty(town))
        {
            query = query.Where(i => i.Premises!.Town == town);
        }

        if (riskRating.HasValue)
        {
            query = query.Where(i => i.Premises!.RiskRating == riskRating.Value);
        }

        var inspectionsThisMonth = await query
            .Where(i => i.InspectionDate >= startOfMonth)
            .CountAsync();

        var failedInspectionsThisMonth = await query
            .Where(i => i.InspectionDate >= startOfMonth && i.Outcome == InspectionOutcome.Fail)
            .CountAsync();

        var overdueQuery = _db.FollowUps.Include(f => f.Inspection).ThenInclude(i => i.Premises).AsQueryable();

        if (!string.IsNullOrEmpty(town))
        {
            overdueQuery = overdueQuery.Where(f => f.Inspection!.Premises!.Town == town);
        }

        if (riskRating.HasValue)
        {
            overdueQuery = overdueQuery.Where(f => f.Inspection!.Premises!.RiskRating == riskRating.Value);
        }

        var overdueFollowUps = await overdueQuery
            .Where(f => f.Status == FollowUpStatus.Open && f.DueDate < DateTime.Today)
            .CountAsync();

        var towns = await _db.Premises.Select(p => p.Town).Distinct().ToListAsync();

        var viewModel = new DashboardViewModel
        {
            InspectionsThisMonth = inspectionsThisMonth,
            FailedInspectionsThisMonth = failedInspectionsThisMonth,
            OverdueFollowUps = overdueFollowUps,
            SelectedTown = town,
            SelectedRiskRating = riskRating,
            Towns = towns
        };

        return View(viewModel);
    }
}