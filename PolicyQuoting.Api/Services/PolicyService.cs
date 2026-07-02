using Microsoft.EntityFrameworkCore;
using PolicyQuoting.Api.Data;
using PolicyQuoting.Api.Exceptions;
using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Services;

public class PolicyService : IPolicyService
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public PolicyService(AppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Policy> AcceptQuoteAsync(int quoteId)
    {
        var quote = await _db.Quotes.FirstOrDefaultAsync(q => q.Id == quoteId)
            ?? throw new NotFoundException($"Quote {quoteId} was not found.");

        EnsureCanAccessQuote(quote);

        if (quote.ExpiresAt < DateTime.UtcNow && quote.Status == QuoteStatus.Quoted)
        {
            quote.Status = QuoteStatus.Expired;
            await _db.SaveChangesAsync();
        }

        if (quote.Status != QuoteStatus.Quoted)
        {
            throw new ConflictException($"Quote {quoteId} cannot be accepted because its status is {quote.Status}.");
        }

        quote.Status = QuoteStatus.Accepted;

        var policy = new Policy
        {
            Quote = quote,
            PolicyNumber = GeneratePolicyNumber(),
            EffectiveDate = DateOnly.FromDateTime(DateTime.UtcNow),
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
            Status = PolicyStatus.Active
        };

        _db.Policies.Add(policy);
        await _db.SaveChangesAsync();

        return policy;
    }

    public async Task<Policy> GetPolicyAsync(int id)
    {
        var policy = await _db.Policies
            .Include(p => p.Quote)
            .ThenInclude(q => q.Customer)
            .Include(p => p.Quote)
            .ThenInclude(q => q.Vehicle)
            .FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException($"Policy {id} was not found.");

        EnsureCanAccessQuote(policy.Quote);
        return policy;
    }

    public async Task<List<Policy>> GetAllPoliciesAsync()
    {
        // Reviewers see every policy; policyholders see only their own (derived through
        // the owning quote). The filter runs as a SQL WHERE, not in memory.
        var query = _db.Policies.AsQueryable();

        if (!_currentUser.IsReviewer)
        {
            query = query.Where(p => p.Quote.UserId == _currentUser.UserId);
        }

        return await query.ToListAsync();
    }

    // Ownership of a policy is derived from the quote it was issued from.
    private void EnsureCanAccessQuote(Quote quote)
    {
        if (_currentUser.IsReviewer)
        {
            return;
        }

        if (quote.UserId is null || quote.UserId != _currentUser.UserId)
        {
            throw new ForbiddenException("You are not allowed to access this policy.");
        }
    }

    private static string GeneratePolicyNumber()
    {
        return $"POL-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpperInvariant()}";
    }
}
