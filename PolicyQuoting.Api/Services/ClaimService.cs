using Microsoft.EntityFrameworkCore;
using PolicyQuoting.Api.Data;
using PolicyQuoting.Api.Dtos;
using PolicyQuoting.Api.Exceptions;
using PolicyQuoting.Api.Fraud;
using PolicyQuoting.Api.Models;
using PolicyQuoting.Api.Realtime;

namespace PolicyQuoting.Api.Services;

public class ClaimService : IClaimService
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IClaimNotifier _notifier;
    private readonly IFraudScorer _fraudScorer;

    public ClaimService(AppDbContext db, ICurrentUser currentUser, IClaimNotifier notifier, IFraudScorer fraudScorer)
    {
        _db = db;
        _currentUser = currentUser;
        _notifier = notifier;
        _fraudScorer = fraudScorer;
    }

    // Single source of truth for the state machine: the set of legal (from -> to) moves.
    // Any transition not listed here is rejected. Approved/Rejected appear only as
    // targets, never as sources, which makes them terminal states.
    private static readonly HashSet<(ClaimStatus From, ClaimStatus To)> AllowedTransitions = new()
    {
        (ClaimStatus.Submitted, ClaimStatus.UnderReview),
        (ClaimStatus.UnderReview, ClaimStatus.Approved),
        (ClaimStatus.UnderReview, ClaimStatus.Rejected),
    };

    public async Task<Claim> FileClaimAsync(FileClaimRequest request)
    {
        // Include the owning quote (for ownership) plus its vehicle and customer, which
        // the fraud model needs as features.
        var policy = await _db.Policies
            .Include(p => p.Quote).ThenInclude(q => q.Vehicle)
            .Include(p => p.Quote).ThenInclude(q => q.Customer)
            .FirstOrDefaultAsync(p => p.Id == request.PolicyId)
            ?? throw new NotFoundException($"Policy {request.PolicyId} was not found.");

        EnsureCanAccessPolicy(policy);

        if (policy.Status != PolicyStatus.Active)
        {
            throw new ConflictException(
                $"A claim cannot be filed against policy {policy.Id} because its status is {policy.Status}.");
        }

        var now = DateTime.UtcNow;
        var claim = new Claim
        {
            PolicyId = policy.Id,
            IncidentDate = request.IncidentDate,
            Description = request.Description,
            ClaimedAmount = request.ClaimedAmount,
            Status = ClaimStatus.Submitted,
            CreatedAt = now,
            LastUpdatedAt = now
        };

        // Score for fraud at file-time and persist the assessment with the claim.
        var features = FraudFeatureExtractor.Extract(
            request.IncidentDate, request.ClaimedAmount,
            policy, policy.Quote.Vehicle, policy.Quote.Customer,
            DateOnly.FromDateTime(now));
        var assessment = _fraudScorer.Score(features);
        claim.FraudScore = assessment.Score;
        claim.FraudRisk = assessment.Risk;

        _db.Claims.Add(claim);
        await _db.SaveChangesAsync();

        await _notifier.NotifyAsync(policy.Quote.UserId, ClaimNotification.For(claim, "Filed"));
        return claim;
    }

    public async Task<Claim> GetClaimAsync(int id)
    {
        // Load the claim with its policy's owning quote so ownership can be checked.
        var claim = await _db.Claims
            .Include(c => c.Policy)
            .ThenInclude(p => p.Quote)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NotFoundException($"Claim {id} was not found.");

        EnsureCanAccessClaim(claim);
        return claim;
    }

    public async Task<List<Claim>> GetClaimsAsync(int? policyId)
    {
        var query = _db.Claims.AsQueryable();

        if (policyId is not null)
        {
            query = query.Where(c => c.PolicyId == policyId);
        }

        // Policyholders only see claims on policies they own (derived via the quote).
        if (!_currentUser.IsReviewer)
        {
            query = query.Where(c => c.Policy.Quote.UserId == _currentUser.UserId);
        }

        return await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
    }

    public async Task<Claim> StartReviewAsync(int id)
    {
        var claim = await GetClaimAsync(id);
        Transition(claim, ClaimStatus.UnderReview);
        await _db.SaveChangesAsync();
        await _notifier.NotifyAsync(claim.Policy.Quote.UserId, ClaimNotification.For(claim, "StatusChanged"));
        return claim;
    }

    public async Task<Claim> ApproveAsync(int id, decimal approvedAmount)
    {
        var claim = await GetClaimAsync(id);

        if (approvedAmount <= 0 || approvedAmount > claim.ClaimedAmount)
        {
            throw new ConflictException(
                $"Approved amount must be greater than 0 and no more than the claimed amount ({claim.ClaimedAmount}).");
        }

        Transition(claim, ClaimStatus.Approved);
        claim.ApprovedAmount = approvedAmount;
        await _db.SaveChangesAsync();
        await _notifier.NotifyAsync(claim.Policy.Quote.UserId, ClaimNotification.For(claim, "StatusChanged"));
        return claim;
    }

    public async Task<Claim> RejectAsync(int id, string resolutionNotes)
    {
        var claim = await GetClaimAsync(id);
        Transition(claim, ClaimStatus.Rejected);
        claim.ResolutionNotes = resolutionNotes;
        await _db.SaveChangesAsync();
        await _notifier.NotifyAsync(claim.Policy.Quote.UserId, ClaimNotification.For(claim, "StatusChanged"));
        return claim;
    }

    // Ownership of a claim is derived: Claim -> Policy -> Quote -> UserId.
    private void EnsureCanAccessClaim(Claim claim) => EnsureOwnsQuoteUser(claim.Policy.Quote.UserId);

    private void EnsureCanAccessPolicy(Policy policy) => EnsureOwnsQuoteUser(policy.Quote.UserId);

    private void EnsureOwnsQuoteUser(int? ownerUserId)
    {
        if (_currentUser.IsReviewer)
        {
            return;
        }

        if (ownerUserId is null || ownerUserId != _currentUser.UserId)
        {
            throw new ForbiddenException("You are not allowed to access this claim.");
        }
    }

    // Enforces the state machine and stamps LastUpdatedAt. Throws if the move is illegal.
    private static void Transition(Claim claim, ClaimStatus to)
    {
        if (!AllowedTransitions.Contains((claim.Status, to)))
        {
            throw new ConflictException(
                $"Cannot change claim {claim.Id} from {claim.Status} to {to}.");
        }

        claim.Status = to;
        claim.LastUpdatedAt = DateTime.UtcNow;
    }
}
