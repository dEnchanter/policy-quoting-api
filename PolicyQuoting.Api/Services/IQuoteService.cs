using PolicyQuoting.Api.Dtos;
using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Services;

public interface IQuoteService
{
    Task<Quote> CreateQuoteAsync(CreateQuoteRequest request);
    Task<Quote> GetQuoteAsync(int id);
}
