using Microsoft.AspNetCore.SignalR;

namespace PolicyQuoting.Api.Realtime;

// The real notifier: pushes over SignalR to the owning policyholder's group and the
// reviewers group. Best-effort and in-process — it runs after the DB change is
// committed, so a failed push does not roll anything back. To scale across servers,
// back SignalR with Redis or Azure SignalR Service; no change is needed here.
public class SignalRClaimNotifier : IClaimNotifier
{
    private readonly IHubContext<ClaimsHub> _hub;

    public SignalRClaimNotifier(IHubContext<ClaimsHub> hub)
    {
        _hub = hub;
    }

    public async Task NotifyAsync(int? ownerUserId, ClaimNotification notification)
    {
        if (ownerUserId is int userId)
        {
            await _hub.Clients.Group(ClaimsHub.UserGroup(userId))
                .SendAsync(ClaimsHub.ReceiveMethod, notification);
        }

        await _hub.Clients.Group(ClaimsHub.ReviewersGroup)
            .SendAsync(ClaimsHub.ReceiveMethod, notification);
    }
}
