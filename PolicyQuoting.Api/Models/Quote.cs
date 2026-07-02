namespace PolicyQuoting.Api.Models;

public class Quote
{
    public int Id { get; set; }

    // The user who created this quote. Nullable because pre-auth quotes have no owner;
    // new quotes always set it. This is the "ownership root" — Policy and Claim derive
    // their owner by walking back to here.
    public int? UserId { get; set; }
    public User? User { get; set; }

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;

    public decimal PremiumAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public QuoteStatus Status { get; set; } = QuoteStatus.Quoted;
}
