using Microsoft.EntityFrameworkCore;
using PolicyQuoting.Api.Data;
using PolicyQuoting.Api.Dtos;
using PolicyQuoting.Api.Exceptions;
using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Services;

public class QuoteService : IQuoteService
{
    private readonly AppDbContext _db;
    private readonly IPremiumCalculator _premiumCalculator;
    private readonly ICurrentUser _currentUser;

    public QuoteService(AppDbContext db, IPremiumCalculator premiumCalculator, ICurrentUser currentUser)
    {
        _db = db;
        _premiumCalculator = premiumCalculator;
        _currentUser = currentUser;
    }

    public async Task<Quote> CreateQuoteAsync(CreateQuoteRequest request)
    {
        var customer = new Customer
        {
            FirstName = request.Customer.FirstName,
            LastName = request.Customer.LastName,
            DateOfBirth = request.Customer.DateOfBirth,
            LicenseNumber = request.Customer.LicenseNumber
        };

        var vehicle = new Vehicle
        {
            Make = request.Vehicle.Make,
            Model = request.Vehicle.Model,
            Year = request.Vehicle.Year,
            Value = request.Vehicle.Value
        };

        var premium = _premiumCalculator.Calculate(customer.DateOfBirth, vehicle.Year, vehicle.Value);

        var quote = new Quote
        {
            UserId = _currentUser.UserId,   // stamp ownership with the caller
            Customer = customer,
            Vehicle = vehicle,
            PremiumAmount = premium,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            Status = QuoteStatus.Quoted
        };

        _db.Quotes.Add(quote);
        await _db.SaveChangesAsync();

        return quote;
    }

    public async Task<Quote> GetQuoteAsync(int id)
    {
        var quote = await _db.Quotes
            .Include(q => q.Customer)
            .Include(q => q.Vehicle)
            .FirstOrDefaultAsync(q => q.Id == id)
            ?? throw new NotFoundException($"Quote {id} was not found.");

        EnsureCanAccess(quote);
        return quote;
    }

    // A policyholder may only touch their own quote; a reviewer may touch any.
    private void EnsureCanAccess(Quote quote)
    {
        if (_currentUser.IsReviewer)
        {
            return;
        }

        if (quote.UserId is null || quote.UserId != _currentUser.UserId)
        {
            throw new ForbiddenException($"You are not allowed to access quote {quote.Id}.");
        }
    }
}
