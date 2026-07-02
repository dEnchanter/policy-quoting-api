using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PolicyQuoting.Api.Data;
using PolicyQuoting.Api.Dtos;
using PolicyQuoting.Api.Exceptions;
using PolicyQuoting.Api.Models;
using PolicyQuoting.Api.Services;

namespace PolicyQuoting.Api.Tests;

// Backs the DbContext with a SQLite in-memory database. The connection must stay open
// for the lifetime of the test, otherwise the in-memory DB is discarded. IDisposable
// (via IAsyncLifetime would also work) closes it after each test.
public class ClaimServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly ClaimService _service;

    public ClaimServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        // These tests exercise the state machine, not ownership, so act as a Reviewer
        // (reviewers bypass ownership checks). Ownership is covered separately.
        _service = new ClaimService(_db, FakeCurrentUser.Reviewer(), new NullClaimNotifier(), new FakeFraudScorer());
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    // Seeds a policy (Active by default) and returns its id. A Policy requires a Quote
    // (which requires a Customer and Vehicle), so we build the whole graph — EF inserts
    // all of it, satisfying the foreign keys that SQLite enforces.
    private async Task<int> SeedPolicyAsync(PolicyStatus status = PolicyStatus.Active)
    {
        var quote = new Quote
        {
            Customer = new Customer
            {
                FirstName = "Test",
                LastName = "Driver",
                DateOfBirth = new DateOnly(1990, 1, 1),
                LicenseNumber = "LIC-TEST"
            },
            Vehicle = new Vehicle { Make = "Toyota", Model = "Corolla", Year = 2020, Value = 18000m },
            PremiumAmount = 860m,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            Status = QuoteStatus.Accepted
        };

        var policy = new Policy
        {
            Quote = quote,
            PolicyNumber = "POL-TEST",
            EffectiveDate = DateOnly.FromDateTime(DateTime.UtcNow),
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
            Status = status
        };
        _db.Policies.Add(policy);
        await _db.SaveChangesAsync();
        return policy.Id;
    }

    private static FileClaimRequest ClaimRequest(int policyId, decimal claimed = 1000m) => new()
    {
        PolicyId = policyId,
        IncidentDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
        Description = "Rear-ended at a junction",
        ClaimedAmount = claimed
    };

    [Fact]
    public async Task FileClaim_AgainstActivePolicy_StartsInSubmitted()
    {
        var policyId = await SeedPolicyAsync();

        var claim = await _service.FileClaimAsync(ClaimRequest(policyId));

        Assert.Equal(ClaimStatus.Submitted, claim.Status);
        Assert.Equal(policyId, claim.PolicyId);
    }

    [Fact]
    public async Task FileClaim_StoresFraudAssessmentAtFileTime()
    {
        var policyId = await SeedPolicyAsync();

        // The test service uses FakeFraudScorer (score 0.2 -> Low band).
        var claim = await _service.FileClaimAsync(ClaimRequest(policyId));

        Assert.Equal(0.2, claim.FraudScore);
        Assert.Equal(FraudRisk.Low, claim.FraudRisk);
    }

    [Fact]
    public async Task FileClaim_AgainstMissingPolicy_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.FileClaimAsync(ClaimRequest(999)));
    }

    [Fact]
    public async Task FileClaim_AgainstCancelledPolicy_ThrowsConflict()
    {
        var policyId = await SeedPolicyAsync(PolicyStatus.Cancelled);

        await Assert.ThrowsAsync<ConflictException>(
            () => _service.FileClaimAsync(ClaimRequest(policyId)));
    }

    [Fact]
    public async Task HappyPath_Submitted_Review_Approved()
    {
        var policyId = await SeedPolicyAsync();
        var claim = await _service.FileClaimAsync(ClaimRequest(policyId, claimed: 1000m));

        await _service.StartReviewAsync(claim.Id);
        var approved = await _service.ApproveAsync(claim.Id, 800m);

        Assert.Equal(ClaimStatus.Approved, approved.Status);
        Assert.Equal(800m, approved.ApprovedAmount);
    }

    [Fact]
    public async Task Reject_FromUnderReview_SetsRejectedAndNotes()
    {
        var policyId = await SeedPolicyAsync();
        var claim = await _service.FileClaimAsync(ClaimRequest(policyId));
        await _service.StartReviewAsync(claim.Id);

        var rejected = await _service.RejectAsync(claim.Id, "Incident not covered by policy.");

        Assert.Equal(ClaimStatus.Rejected, rejected.Status);
        Assert.Equal("Incident not covered by policy.", rejected.ResolutionNotes);
    }

    [Fact]
    public async Task Approve_WithoutReview_ThrowsConflict()
    {
        var policyId = await SeedPolicyAsync();
        var claim = await _service.FileClaimAsync(ClaimRequest(policyId));

        // Submitted -> Approved is not an allowed transition.
        await Assert.ThrowsAsync<ConflictException>(
            () => _service.ApproveAsync(claim.Id, 500m));
    }

    [Fact]
    public async Task StartReview_Twice_ThrowsConflict()
    {
        var policyId = await SeedPolicyAsync();
        var claim = await _service.FileClaimAsync(ClaimRequest(policyId));
        await _service.StartReviewAsync(claim.Id);

        // UnderReview -> UnderReview is not allowed.
        await Assert.ThrowsAsync<ConflictException>(
            () => _service.StartReviewAsync(claim.Id));
    }

    [Fact]
    public async Task Transition_OutOfTerminalState_ThrowsConflict()
    {
        var policyId = await SeedPolicyAsync();
        var claim = await _service.FileClaimAsync(ClaimRequest(policyId));
        await _service.StartReviewAsync(claim.Id);
        await _service.ApproveAsync(claim.Id, 500m);

        // Approved is terminal: cannot reject afterwards.
        await Assert.ThrowsAsync<ConflictException>(
            () => _service.RejectAsync(claim.Id, "changed my mind"));
    }

    [Theory]
    [InlineData(0)]      // zero not allowed
    [InlineData(-100)]   // negative not allowed
    [InlineData(1500)]   // exceeds claimed amount (1000)
    public async Task Approve_WithInvalidAmount_ThrowsConflict(decimal approvedAmount)
    {
        var policyId = await SeedPolicyAsync();
        var claim = await _service.FileClaimAsync(ClaimRequest(policyId, claimed: 1000m));
        await _service.StartReviewAsync(claim.Id);

        await Assert.ThrowsAsync<ConflictException>(
            () => _service.ApproveAsync(claim.Id, approvedAmount));
    }
}
