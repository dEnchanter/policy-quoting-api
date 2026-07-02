using PolicyQuoting.Api.Dtos;
using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Services;

public interface IClaimService
{
    Task<Claim> FileClaimAsync(FileClaimRequest request);
    Task<Claim> GetClaimAsync(int id);
    Task<List<Claim>> GetClaimsAsync(int? policyId);
    Task<Claim> StartReviewAsync(int id);
    Task<Claim> ApproveAsync(int id, decimal approvedAmount);
    Task<Claim> RejectAsync(int id, string resolutionNotes);
}
