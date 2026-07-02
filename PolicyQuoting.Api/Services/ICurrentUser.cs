using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Services;

// Read-only view of the authenticated caller, derived from the JWT claims. Injected
// into services so they can filter data and enforce ownership without touching HTTP.
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    int? UserId { get; }
    UserRole? Role { get; }
    bool IsReviewer { get; }
}
