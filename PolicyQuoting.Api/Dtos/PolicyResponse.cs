using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Dtos;

public class PolicyResponse
{
    public int Id { get; set; }
    public int QuoteId { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
    public DateOnly EffectiveDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public string Status { get; set; } = string.Empty;

    public static PolicyResponse FromEntity(Policy policy) => new()
    {
        Id = policy.Id,
        QuoteId = policy.QuoteId,
        PolicyNumber = policy.PolicyNumber,
        EffectiveDate = policy.EffectiveDate,
        ExpiryDate = policy.ExpiryDate,
        Status = policy.Status.ToString()
    };
}
