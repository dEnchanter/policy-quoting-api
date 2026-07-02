using Microsoft.EntityFrameworkCore;
using PolicyQuoting.Api.Data;
using PolicyQuoting.Api.Dtos;
using PolicyQuoting.Api.Exceptions;
using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Services;

public class ClaimService : IClaimService
{
    private readonly AppDbContext _db;

    public ClaimService(AppDbContext db)
    {
        _db = db;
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
        var policy = await _db.Policies.FirstOrDefaultAsync(p => p.Id == request.PolicyId)
            ?? throw new NotFoundException($"Policy {request.PolicyId} was not found.");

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

        _db.Claims.Add(claim);
        await _db.SaveChangesAsync();

        return claim;
    }

    public async Task<Claim> GetClaimAsync(int id)
    {
        return await _db.Claims.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NotFoundException($"Claim {id} was not found.");
    }

    public async Task<List<Claim>> GetClaimsAsync(int? policyId)
    {
        var query = _db.Claims.AsQueryable();

        if (policyId is not null)
        {
            query = query.Where(c => c.PolicyId == policyId);
        }

        return await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
    }

    public async Task<Claim> StartReviewAsync(int id)
    {
        var claim = await GetClaimAsync(id);
        Transition(claim, ClaimStatus.UnderReview);
        await _db.SaveChangesAsync();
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
        return claim;
    }

    public async Task<Claim> RejectAsync(int id, string resolutionNotes)
    {
        var claim = await GetClaimAsync(id);
        Transition(claim, ClaimStatus.Rejected);
        claim.ResolutionNotes = resolutionNotes;
        await _db.SaveChangesAsync();
        return claim;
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
