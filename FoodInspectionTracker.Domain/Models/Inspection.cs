using System.ComponentModel.DataAnnotations;

namespace FoodInspectionTracker.Domain.Models;

public class Inspection {
    public int Id { get; set; }

    public int PremisesId { get; set; }

    public DateTime InspectionDate { get; set; }

    [Range(0, 100)]
    public int Score { get; set; } 

    public InspectionOutcome Outcome { get; set; } 

    public string Notes { get; set; } = "";

    public Premises? Premises { get; set; }

    public List<FollowUp> FollowUps { get; set; } = new();
}