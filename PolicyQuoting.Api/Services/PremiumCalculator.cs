namespace PolicyQuoting.Api.Services;

public class PremiumCalculator : IPremiumCalculator
{
    private const decimal BasePremium = 500m;
    private const decimal VehicleValueRate = 0.02m;

    public decimal Calculate(DateOnly driverDateOfBirth, int vehicleYear, decimal vehicleValue)
    {
        var age = CalculateAge(driverDateOfBirth);
        var vehicleAge = DateTime.UtcNow.Year - vehicleYear;

        var premium = BasePremium + (vehicleValue * VehicleValueRate);
        premium *= AgeRiskMultiplier(age);
        premium *= VehicleAgeMultiplier(vehicleAge);

        return Math.Round(premium, 2);
    }

    private static int CalculateAge(DateOnly dateOfBirth)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }

    private static decimal AgeRiskMultiplier(int age) => age switch
    {
        < 18 => throw new ArgumentOutOfRangeException(nameof(age), "Driver must be at least 18 years old."),
        < 25 => 1.75m,
        < 30 => 1.25m,
        < 65 => 1.0m,
        _ => 1.15m
    };

    private static decimal VehicleAgeMultiplier(int vehicleAge) => vehicleAge switch
    {
        < 0 => throw new ArgumentOutOfRangeException(nameof(vehicleAge), "Vehicle year cannot be in the future."),
        <= 3 => 1.1m,
        <= 10 => 1.0m,
        _ => 0.9m
    };
}
