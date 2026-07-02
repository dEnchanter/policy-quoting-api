using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolicyQuoting.Api.Dtos;
using PolicyQuoting.Api.Services;

namespace PolicyQuoting.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/quotes")]
public class QuotesController : ControllerBase
{
    private readonly IQuoteService _quoteService;
    private readonly IPolicyService _policyService;

    public QuotesController(IQuoteService quoteService, IPolicyService policyService)
    {
        _quoteService = quoteService;
        _policyService = policyService;
    }

    [HttpPost]
    public async Task<ActionResult<QuoteResponse>> CreateQuote(CreateQuoteRequest request)
    {
        var quote = await _quoteService.CreateQuoteAsync(request);
        var response = QuoteResponse.FromEntity(quote);
        return CreatedAtAction(nameof(GetQuote), new { id = quote.Id }, response);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<QuoteResponse>> GetQuote(int id)
    {
        var quote = await _quoteService.GetQuoteAsync(id);
        return Ok(QuoteResponse.FromEntity(quote));
    }

    [HttpPost("{id:int}/accept")]
    public async Task<ActionResult<PolicyResponse>> AcceptQuote(int id)
    {
        var policy = await _policyService.AcceptQuoteAsync(id);
        var response = PolicyResponse.FromEntity(policy);
        return CreatedAtAction(nameof(PoliciesController.GetPolicy), "Policies", new { id = policy.Id }, response);
    }
}
