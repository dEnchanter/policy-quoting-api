using PolicyQuoting.Api.Models;
using PolicyQuoting.Api.Services;

namespace PolicyQuoting.Api.Tests;

// Test double for ICurrentUser so services can be exercised without an HTTP context.
public class FakeCurrentUser : ICurrentUser
{
    public FakeCurrentUser(int? userId, UserRole? role)
    {
        UserId = userId;
        Role = role;
    }

    public bool IsAuthenticated => UserId is not null;
    public int? UserId { get; }
    public UserRole? Role { get; }
    public bool IsReviewer => Role == UserRole.Reviewer;

    public static FakeCurrentUser Reviewer(int id = 1) => new(id, UserRole.Reviewer);
    public static FakeCurrentUser Policyholder(int id) => new(id, UserRole.Policyholder);
}
