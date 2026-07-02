using System.ComponentModel.DataAnnotations;

namespace PolicyQuoting.Api.Dtos;

public class CreateQuoteRequest
{
    [Required]
    public CustomerInput Customer { get; set; } = null!;

    [Required]
    public VehicleInput Vehicle { get; set; } = null!;
}
