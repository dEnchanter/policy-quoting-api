namespace PolicyQuoting.Api.Realtime;

// Abstracts the act of pushing a claim update out to interested clients. ClaimService
// depends on this rather than on SignalR types directly, which keeps the service free
// of transport concerns and trivial to unit-test with a no-op implementation.
public interface IClaimNotifier
{
    Task NotifyAsync(int? ownerUserId, ClaimNotification notification);
}
