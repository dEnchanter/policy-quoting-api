namespace PolicyQuoting.Api.Models;

public class Claim
{
    public int Id { get; set; }

    public int PolicyId { get; set; }
    public Policy Policy { get; set; } = null!;

    public DateOnly IncidentDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal ClaimedAmount { get; set; }
    public decimal? ApprovedAmount { get; set; }
    public string? ResolutionNotes { get; set; }

    public ClaimStatus Status { get; set; } = ClaimStatus.Submitted;
    public DateTime CreatedAt { get; set; }
    public DateTime LastUpdatedAt { get; set; }

    // Machine-learned fraud assessment, computed when the claim is filed.
    // Null for claims filed before scoring existed.
    public double? FraudScore { get; set; }
    public FraudRisk? FraudRisk { get; set; }
}
