using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using PolicyQuoting.Api.Models;
using PolicyQuoting.Api.Services;

namespace PolicyQuoting.Api.Tests;

public class JwtTokenServiceTests
{
    private static JwtTokenService CreateService() =>
        new(Options.Create(new JwtOptions
        {
            Key = "this-is-a-sufficiently-long-test-signing-key-1234567890",
            Issuer = "test-issuer",
            Audience = "test-audience",
            ExpiryMinutes = 30
        }));

    [Fact]
    public void CreateToken_EmbedsUserIdEmailAndRoleClaims()
    {
        var user = new User { Id = 42, Email = "reviewer@example.com", Role = UserRole.Reviewer };

        var result = CreateService().CreateToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);

        Assert.Equal("42", jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal("reviewer@example.com", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal("Reviewer", jwt.Claims.First(c => c.Type == ClaimTypes.Role).Value);
    }

    [Fact]
    public void CreateToken_SetsExpiryAndIssuerAudience()
    {
        var result = CreateService().CreateToken(new User { Id = 1, Email = "a@b.com", Role = UserRole.Policyholder });
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);

        Assert.Equal("test-issuer", jwt.Issuer);
        Assert.Contains("test-audience", jwt.Audiences);
        Assert.True(result.ExpiresAt > DateTime.UtcNow);
    }
}
