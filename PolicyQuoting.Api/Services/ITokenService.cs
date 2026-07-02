using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Services;

public record TokenResult(string Token, DateTime ExpiresAt);

public interface ITokenService
{
    TokenResult CreateToken(User user);
}
