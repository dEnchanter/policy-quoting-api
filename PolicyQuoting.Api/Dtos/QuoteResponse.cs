using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Dtos;

public class QuoteResponse
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int VehicleId { get; set; }
    public decimal PremiumAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string Status { get; set; } = string.Empty;

    public static QuoteResponse FromEntity(Quote quote) => new()
    {
        Id = quote.Id,
        CustomerId = quote.CustomerId,
        VehicleId = quote.VehicleId,
        PremiumAmount = quote.PremiumAmount,
        CreatedAt = quote.CreatedAt,
        ExpiresAt = quote.ExpiresAt,
        Status = quote.Status.ToString()
    };
}
