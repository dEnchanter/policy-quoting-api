using Microsoft.AspNetCore.Identity;
using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Services;

// Thin wrapper over the framework's PasswordHasher<T>, which uses PBKDF2 with a random
// per-password salt and many iterations. The salt is stored inside the hash string, so
// Verify needs only the stored hash and the candidate password.
public class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _inner = new();

    public string Hash(string password) =>
        _inner.HashPassword(user: null!, password);

    public bool Verify(string hash, string password)
    {
        var result = _inner.VerifyHashedPassword(user: null!, hash, password);
        return result != PasswordVerificationResult.Failed;
    }
}
