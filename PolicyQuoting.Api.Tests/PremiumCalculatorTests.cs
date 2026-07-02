using PolicyQuoting.Api.Services;

namespace PolicyQuoting.Api.Tests;

public class PremiumCalculatorTests
{
    private readonly PremiumCalculator _calculator = new();

    private static DateOnly BirthDateForAge(int age) =>
        DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-age);

    [Theory]
    [InlineData(40, 5, 20000, 900.00)]   // no surcharges: base 500 + 2% of value
    [InlineData(20, 1, 10000, 1347.50)]  // young driver (1.75x) + new vehicle (1.1x)
    [InlineData(27, 5, 10000, 875.00)]   // driver 25-29 (1.25x), mid-age vehicle (1.0x)
    [InlineData(70, 5, 10000, 805.00)]   // senior driver (1.15x)
    [InlineData(40, 15, 10000, 630.00)]  // old vehicle (0.9x)
    public void Calculate_AppliesExpectedMultipliers(int driverAge, int vehicleAge, decimal vehicleValue, decimal expectedPremium)
    {
        var dateOfBirth = BirthDateForAge(driverAge);
        var vehicleYear = DateTime.UtcNow.Year - vehicleAge;

        var premium = _calculator.Calculate(dateOfBirth, vehicleYear, vehicleValue);

        Assert.Equal(expectedPremium, premium);
    }

    [Fact]
    public void Calculate_ThrowsForUnderageDriver()
    {
        var dateOfBirth = BirthDateForAge(17);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _calculator.Calculate(dateOfBirth, DateTime.UtcNow.Year - 5, 10000));
    }

    [Fact]
    public void Calculate_ThrowsForFutureVehicleYear()
    {
        var dateOfBirth = BirthDateForAge(30);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _calculator.Calculate(dateOfBirth, DateTime.UtcNow.Year + 1, 10000));
    }
}
