using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolicyQuoting.Api.Dtos;
using PolicyQuoting.Api.Models;
using PolicyQuoting.Api.Services;

namespace PolicyQuoting.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/claims")]
public class ClaimsController : ControllerBase
{
    private readonly IClaimService _claimService;
    private readonly ICurrentUser _currentUser;

    public ClaimsController(IClaimService claimService, ICurrentUser currentUser)
    {
        _claimService = claimService;
        _currentUser = currentUser;
    }

    // Fraud fields are surfaced only to reviewers; policyholders never see a score.
    private bool ShowFraud => _currentUser.IsReviewer;

    [HttpPost]
    public async Task<ActionResult<ClaimResponse>> FileClaim(FileClaimRequest request)
    {
        var claim = await _claimService.FileClaimAsync(request);
        var response = ClaimResponse.FromEntity(claim, ShowFraud);
        return CreatedAtAction(nameof(GetClaim), new { id = claim.Id }, response);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClaimResponse>> GetClaim(int id)
    {
        var claim = await _claimService.GetClaimAsync(id);
        return Ok(ClaimResponse.FromEntity(claim, ShowFraud));
    }

    [HttpGet]
    public async Task<ActionResult<List<ClaimResponse>>> GetClaims([FromQuery] int? policyId)
    {
        var claims = await _claimService.GetClaimsAsync(policyId);
        return Ok(claims.Select(c => ClaimResponse.FromEntity(c, ShowFraud)).ToList());
    }

    // Claim transitions are reviewer-only. The role name matches UserRole.Reviewer,
    // which is written into the JWT's role claim at login.
    [HttpPost("{id:int}/start-review")]
    [Authorize(Roles = nameof(UserRole.Reviewer))]
    public async Task<ActionResult<ClaimResponse>> StartReview(int id)
    {
        var claim = await _claimService.StartReviewAsync(id);
        return Ok(ClaimResponse.FromEntity(claim, ShowFraud));
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = nameof(UserRole.Reviewer))]
    public async Task<ActionResult<ClaimResponse>> Approve(int id, ApproveClaimRequest request)
    {
        var claim = await _claimService.ApproveAsync(id, request.ApprovedAmount);
        return Ok(ClaimResponse.FromEntity(claim, ShowFraud));
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = nameof(UserRole.Reviewer))]
    public async Task<ActionResult<ClaimResponse>> Reject(int id, RejectClaimRequest request)
    {
        var claim = await _claimService.RejectAsync(id, request.ResolutionNotes);
        return Ok(ClaimResponse.FromEntity(claim, ShowFraud));
    }
}
