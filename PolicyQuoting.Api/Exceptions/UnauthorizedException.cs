namespace PolicyQuoting.Api.Exceptions;

// Bad credentials at login. (Missing/invalid token on a protected endpoint is handled
// automatically by the JWT middleware, which returns 401 before our code runs.)
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message)
    {
    }
}
