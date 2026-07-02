using Microsoft.AspNetCore.Mvc;
using PolicyQuoting.Api.Dtos;
using PolicyQuoting.Api.Services;

namespace PolicyQuoting.Api.Controllers;

[ApiController]
[Route("api/claims")]
public class ClaimsController : ControllerBase
{
    private readonly IClaimService _claimService;

    public ClaimsController(IClaimService claimService)
    {
        _claimService = claimService;
    }

    [HttpPost]
    public async Task<ActionResult<ClaimResponse>> FileClaim(FileClaimRequest request)
    {
        var claim = await _claimService.FileClaimAsync(request);
        var response = ClaimResponse.FromEntity(claim);
        return CreatedAtAction(nameof(GetClaim), new { id = claim.Id }, response);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClaimResponse>> GetClaim(int id)
    {
        var claim = await _claimService.GetClaimAsync(id);
        return Ok(ClaimResponse.FromEntity(claim));
    }

    [HttpGet]
    public async Task<ActionResult<List<ClaimResponse>>> GetClaims([FromQuery] int? policyId)
    {
        var claims = await _claimService.GetClaimsAsync(policyId);
        return Ok(claims.Select(ClaimResponse.FromEntity).ToList());
    }

    [HttpPost("{id:int}/start-review")]
    public async Task<ActionResult<ClaimResponse>> StartReview(int id)
    {
        var claim = await _claimService.StartReviewAsync(id);
        return Ok(ClaimResponse.FromEntity(claim));
    }

    [HttpPost("{id:int}/approve")]
    public async Task<ActionResult<ClaimResponse>> Approve(int id, ApproveClaimRequest request)
    {
        var claim = await _claimService.ApproveAsync(id, request.ApprovedAmount);
        return Ok(ClaimResponse.FromEntity(claim));
    }

    [HttpPost("{id:int}/reject")]
    public async Task<ActionResult<ClaimResponse>> Reject(int id, RejectClaimRequest request)
    {
        var claim = await _claimService.RejectAsync(id, request.ResolutionNotes);
        return Ok(ClaimResponse.FromEntity(claim));
    }
}
