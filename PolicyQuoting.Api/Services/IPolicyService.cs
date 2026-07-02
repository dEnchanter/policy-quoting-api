using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Services;

public interface IPolicyService
{
    Task<Policy> AcceptQuoteAsync(int quoteId);
    Task<Policy> GetPolicyAsync(int id);
    Task<List<Policy>> GetAllPoliciesAsync();
}
