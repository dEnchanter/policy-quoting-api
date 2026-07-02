using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Realtime;

// Real-time channel for claim updates. Clients connect and receive messages; there are
// no server methods for them to call. [Authorize] means only requests carrying a valid
// JWT can establish a connection.
[Authorize]
public class ClaimsHub : Hub
{
    // Group name helpers keep the naming consistent between here and the sender.
    public static string UserGroup(int userId) => $"user-{userId}";
    public const string ReviewersGroup = "reviewers";

    // Client method name the server invokes on connected clients.
    public const string ReceiveMethod = "ReceiveClaimUpdate";

    public override async Task OnConnectedAsync()
    {
        var userIdValue = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(userIdValue, out var userId))
        {
            // Every connection joins the owner's private group so it receives updates
            // for that user's own claims. Two browser tabs = two connections, both here.
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));
        }

        var role = Context.User?.FindFirstValue(ClaimTypes.Role);
        if (Enum.TryParse<UserRole>(role, out var parsed) && parsed == UserRole.Reviewer)
        {
            // Reviewers also join the shared firehose used by the dashboard.
            await Groups.AddToGroupAsync(Context.ConnectionId, ReviewersGroup);
        }

        await base.OnConnectedAsync();
    }
}
