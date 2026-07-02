using PolicyQuoting.Api.Dtos;
using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Services;

public interface IAuthService
{
    Task<User> RegisterAsync(RegisterRequest request);
    Task<TokenResult> LoginAsync(LoginRequest request);
}
