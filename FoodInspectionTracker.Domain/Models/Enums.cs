namespace FoodInspectionTracker.Domain.Models;

public enum RiskRating {
    Low,
    Medium,
    High
}

public enum InspectionOutcome {
    Fail,
    Pass
}

public enum FollowUpStatus {
    Open,
    Closed
}