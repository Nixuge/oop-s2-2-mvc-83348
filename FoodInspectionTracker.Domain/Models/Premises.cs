namespace FoodInspectionTracker.Domain.Models;

public class Premises {
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string Address { get; set; } = "";

    public string Town { get; set; } = "";

    public RiskRating RiskRating { get; set; } 

    public List<Inspection> Inspections { get; set; } = new();
}