using System.ComponentModel.DataAnnotations;

namespace PolicyQuoting.Api.Dtos;

public class RejectClaimRequest
{
    [Required, MaxLength(1000)]
    public string ResolutionNotes { get; set; } = string.Empty;
}
