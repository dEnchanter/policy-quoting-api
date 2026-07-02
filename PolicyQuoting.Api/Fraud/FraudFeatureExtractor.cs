using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Fraud;

// Turns a claim (plus the policy it is filed against, with its quote/vehicle/customer)
// into the feature vector the model expects. Kept separate so the same derivation is
// used consistently and can be unit-tested on its own.
public static class FraudFeatureExtractor
{
    public static FraudFeatures Extract(
        DateOnly incidentDate,
        decimal claimedAmount,
        Policy policy,
        Vehicle vehicle,
        Customer customer,
        DateOnly today)
    {
        var vehicleValue = vehicle.Value <= 0 ? 1m : vehicle.Value;   // guard divide-by-zero

        return new FraudFeatures
        {
            ClaimedAmount = (float)claimedAmount,
            ClaimToVehicleValueRatio = (float)(claimedAmount / vehicleValue),
            DaysPolicyToIncident = DaysBetween(policy.EffectiveDate, incidentDate),
            DaysIncidentToFiling = DaysBetween(incidentDate, today),
            DriverAge = AgeInYears(customer.DateOfBirth, today)
        };
    }

    private static float DaysBetween(DateOnly from, DateOnly to) =>
        (float)(to.DayNumber - from.DayNumber);

    private static float AgeInYears(DateOnly dateOfBirth, DateOnly today)
    {
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }
}
