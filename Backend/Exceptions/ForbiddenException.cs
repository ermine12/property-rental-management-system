namespace Dwelio.API.Exceptions;

/// <summary>Thrown when an authenticated user is not allowed to perform an action. Maps to HTTP 403.</summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message = "You do not have permission to perform this action.")
        : base(message) { }
}
