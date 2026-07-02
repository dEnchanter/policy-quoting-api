using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolicyQuoting.Api.Dtos;
using PolicyQuoting.Api.Services;

namespace PolicyQuoting.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/policies")]
public class PoliciesController : ControllerBase
{
    private readonly IPolicyService _policyService;

    public PoliciesController(IPolicyService policyService)
    {
        _policyService = policyService;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PolicyResponse>> GetPolicy(int id)
    {
        var policy = await _policyService.GetPolicyAsync(id);
        return Ok(PolicyResponse.FromEntity(policy));
    }

    [HttpGet]
    public async Task<ActionResult<List<PolicyResponse>>> GetAllPolicies()
    {
        var policies = await _policyService.GetAllPoliciesAsync();
        return Ok(policies.Select(PolicyResponse.FromEntity).ToList());
    }
}
