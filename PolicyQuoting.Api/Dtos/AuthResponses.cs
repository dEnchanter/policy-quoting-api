using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Dtos;

public class RegisteredUserResponse
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;

    public static RegisteredUserResponse FromEntity(User user) => new()
    {
        Id = user.Id,
        Email = user.Email,
        Role = user.Role.ToString()
    };
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
