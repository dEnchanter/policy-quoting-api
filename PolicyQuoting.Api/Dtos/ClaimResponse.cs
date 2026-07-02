using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Dtos;

public class ClaimResponse
{
    public int Id { get; set; }
    public int PolicyId { get; set; }
    public DateOnly IncidentDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal ClaimedAmount { get; set; }
    public decimal? ApprovedAmount { get; set; }
    public string? ResolutionNotes { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime LastUpdatedAt { get; set; }

    // Fraud assessment — populated only for reviewers (see includeFraud below).
    // Policyholders never see a score on their own claim.
    public double? FraudScore { get; set; }
    public string? FraudRisk { get; set; }

    public static ClaimResponse FromEntity(Claim claim, bool includeFraud = false) => new()
    {
        Id = claim.Id,
        PolicyId = claim.PolicyId,
        IncidentDate = claim.IncidentDate,
        Description = claim.Description,
        ClaimedAmount = claim.ClaimedAmount,
        ApprovedAmount = claim.ApprovedAmount,
        ResolutionNotes = claim.ResolutionNotes,
        Status = claim.Status.ToString(),
        CreatedAt = claim.CreatedAt,
        LastUpdatedAt = claim.LastUpdatedAt,
        FraudScore = includeFraud ? claim.FraudScore : null,
        FraudRisk = includeFraud ? claim.FraudRisk?.ToString() : null
    };
}
