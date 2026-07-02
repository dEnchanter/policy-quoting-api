using System.ComponentModel.DataAnnotations;

namespace PolicyQuoting.Api.Dtos;

public class ApproveClaimRequest
{
    [Range(0.01, 10_000_000)]
    public decimal ApprovedAmount { get; set; }
}
