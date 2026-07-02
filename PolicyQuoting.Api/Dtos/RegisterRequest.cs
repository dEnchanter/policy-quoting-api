using System.ComponentModel.DataAnnotations;
using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Dtos;

public class RegisterRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    // Optional, for demo convenience. In production, creating a Reviewer would be
    // restricted to admins — self-registration would always be a Policyholder.
    public UserRole Role { get; set; } = UserRole.Policyholder;
}
