using FoodInspectionTracker.Domain.Models;

namespace FoodInspectionTracker.MVC.Models;

public class InspectionsIndexViewModel
{
    // Dashboard Stats
    public int InspectionsThisMonth { get; set; }
    public int FailedInspectionsThisMonth { get; set; }
    public int OverdueFollowUps { get; set; }

    // List Data
    public List<Inspection> Inspections { get; set; } = new();

    // Filters
    public string? SearchString { get; set; }
    public string? OutcomeFilter { get; set; }
    public string? TownFilter { get; set; }
    public RiskRating? RiskRatingFilter { get; set; }

    // Dropdowns
    public List<string> Towns { get; set; } = new();
}