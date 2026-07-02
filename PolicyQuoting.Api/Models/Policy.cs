namespace PolicyQuoting.Api.Models;

public class Policy
{
    public int Id { get; set; }

    public int QuoteId { get; set; }
    public Quote Quote { get; set; } = null!;

    public string PolicyNumber { get; set; } = string.Empty;
    public DateOnly EffectiveDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public PolicyStatus Status { get; set; } = PolicyStatus.Active;
}
