namespace PolicyQuoting.Api.Services;

public interface IPremiumCalculator
{
    decimal Calculate(DateOnly driverDateOfBirth, int vehicleYear, decimal vehicleValue);
}
