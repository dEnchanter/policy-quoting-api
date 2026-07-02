using System.ComponentModel.DataAnnotations;

namespace PolicyQuoting.Api.Dtos;

public class FileClaimRequest
{
    [Range(1, int.MaxValue)]
    public int PolicyId { get; set; }

    [Required]
    public DateOnly IncidentDate { get; set; }

    [Required, MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 10_000_000)]
    public decimal ClaimedAmount { get; set; }
}
