using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PolicyQuoting.Api.Data;
using PolicyQuoting.Api.Dtos;
using PolicyQuoting.Api.Exceptions;
using PolicyQuoting.Api.Models;
using PolicyQuoting.Api.Services;

namespace PolicyQuoting.Api.Tests;

// Ownership/authorization behaviour of ClaimService: a policyholder may only touch
// claims on policies they own; a reviewer may touch any.
public class ClaimAuthorizationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;

    private const int OwnerUserId = 100;
    private const int OtherUserId = 200;

    public ClaimAuthorizationTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private ClaimService ServiceAs(ICurrentUser user) => new(_db, user, new NullClaimNotifier(), new FakeFraudScorer());

    // Seeds a user + an owned policy, and returns a filed claim id (filed as the owner).
    private async Task<int> SeedOwnedClaimAsync()
    {
        _db.Users.Add(new User { Id = OwnerUserId, Email = "owner@example.com", PasswordHash = "x", Role = UserRole.Policyholder });
        _db.Users.Add(new User { Id = OtherUserId, Email = "other@example.com", PasswordHash = "x", Role = UserRole.Policyholder });
        await _db.SaveChangesAsync();

        var quote = new Quote
        {
            UserId = OwnerUserId,
            Customer = new Customer { FirstName = "O", LastName = "W", DateOfBirth = new DateOnly(1990, 1, 1), LicenseNumber = "LIC" },
            Vehicle = new Vehicle { Make = "T", Model = "C", Year = 2020, Value = 15000m },
            PremiumAmount = 800m,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            Status = QuoteStatus.Accepted
        };
        var policy = new Policy
        {
            Quote = quote,
            PolicyNumber = "POL-OWN",
            EffectiveDate = DateOnly.FromDateTime(DateTime.UtcNow),
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
            Status = PolicyStatus.Active
        };
        _db.Policies.Add(policy);
        await _db.SaveChangesAsync();

        var request = new FileClaimRequest
        {
            PolicyId = policy.Id,
            IncidentDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
            Description = "test",
            ClaimedAmount = 500m
        };
        var claim = await ServiceAs(FakeCurrentUser.Policyholder(OwnerUserId)).FileClaimAsync(request);
        return claim.Id;
    }

    [Fact]
    public async Task Owner_CanReadOwnClaim()
    {
        var claimId = await SeedOwnedClaimAsync();

        var claim = await ServiceAs(FakeCurrentUser.Policyholder(OwnerUserId)).GetClaimAsync(claimId);

        Assert.Equal(claimId, claim.Id);
    }

    [Fact]
    public async Task OtherPolicyholder_CannotReadClaim()
    {
        var claimId = await SeedOwnedClaimAsync();

        await Assert.ThrowsAsync<ForbiddenException>(
            () => ServiceAs(FakeCurrentUser.Policyholder(OtherUserId)).GetClaimAsync(claimId));
    }

    [Fact]
    public async Task Reviewer_CanReadAnyClaim()
    {
        var claimId = await SeedOwnedClaimAsync();

        var claim = await ServiceAs(FakeCurrentUser.Reviewer()).GetClaimAsync(claimId);

        Assert.Equal(claimId, claim.Id);
    }

    [Fact]
    public async Task List_ForPolicyholder_ReturnsOnlyOwnClaims()
    {
        await SeedOwnedClaimAsync();

        var ownerClaims = await ServiceAs(FakeCurrentUser.Policyholder(OwnerUserId)).GetClaimsAsync(null);
        var otherClaims = await ServiceAs(FakeCurrentUser.Policyholder(OtherUserId)).GetClaimsAsync(null);

        Assert.Single(ownerClaims);
        Assert.Empty(otherClaims);
    }

    [Fact]
    public async Task File_AgainstAnotherUsersPolicy_ThrowsForbidden()
    {
        var claimId = await SeedOwnedClaimAsync();
        var policyId = (await ServiceAs(FakeCurrentUser.Reviewer()).GetClaimAsync(claimId)).PolicyId;

        var request = new FileClaimRequest
        {
            PolicyId = policyId,
            IncidentDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
            Description = "sneaky",
            ClaimedAmount = 100m
        };

        await Assert.ThrowsAsync<ForbiddenException>(
            () => ServiceAs(FakeCurrentUser.Policyholder(OtherUserId)).FileClaimAsync(request));
    }
}
