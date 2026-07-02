using Microsoft.EntityFrameworkCore;
using PolicyQuoting.Api.Data;
using PolicyQuoting.Api.Exceptions;
using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Services;

public class PolicyService : IPolicyService
{
    private readonly AppDbContext _db;

    public PolicyService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Policy> AcceptQuoteAsync(int quoteId)
    {
        var quote = await _db.Quotes.FirstOrDefaultAsync(q => q.Id == quoteId)
            ?? throw new NotFoundException($"Quote {quoteId} was not found.");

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
        return await _db.Policies
            .Include(p => p.Quote)
            .ThenInclude(q => q.Customer)
            .Include(p => p.Quote)
            .ThenInclude(q => q.Vehicle)
            .FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException($"Policy {id} was not found.");
    }

    public async Task<List<Policy>> GetAllPoliciesAsync()
    {
        return await _db.Policies.ToListAsync();
    }

    private static string GeneratePolicyNumber()
    {
        return $"POL-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpperInvariant()}";
    }
}
