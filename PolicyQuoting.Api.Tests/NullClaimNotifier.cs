using PolicyQuoting.Api.Realtime;

namespace PolicyQuoting.Api.Tests;

// No-op notifier for unit tests: ClaimService's business logic doesn't depend on the
// push actually going anywhere.
public class NullClaimNotifier : IClaimNotifier
{
    public Task NotifyAsync(int? ownerUserId, ClaimNotification notification) => Task.CompletedTask;
}
