namespace PolicyQuoting.Api.Exceptions;

// The caller is authenticated but not allowed to access this particular resource
// (e.g. a policyholder trying to view someone else's claim). Maps to HTTP 403.
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message)
    {
    }
}
