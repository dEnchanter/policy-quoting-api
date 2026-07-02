using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Realtime;

// The payload pushed to clients over SignalR when a claim is filed or changes status.
public record ClaimNotification(
    string Action,      // "Filed" or "StatusChanged"
    int ClaimId,
    int PolicyId,
    string Status,
    DateTime At)
{
    public static ClaimNotification For(Claim claim, string action) =>
        new(action, claim.Id, claim.PolicyId, claim.Status.ToString(), DateTime.UtcNow);
}
