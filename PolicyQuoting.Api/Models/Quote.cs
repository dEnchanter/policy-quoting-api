namespace PolicyQuoting.Api.Models;

public class Quote
{
    public int Id { get; set; }

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;

    public decimal PremiumAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public QuoteStatus Status { get; set; } = QuoteStatus.Quoted;
}
