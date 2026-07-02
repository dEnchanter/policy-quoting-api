using System.ComponentModel.DataAnnotations;

namespace PolicyQuoting.Api.Dtos;

public class VehicleInput
{
    [Required, MaxLength(50)]
    public string Make { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Model { get; set; } = string.Empty;

    [Range(1980, 2100)]
    public int Year { get; set; }

    [Range(0.01, 1_000_000)]
    public decimal Value { get; set; }
}
