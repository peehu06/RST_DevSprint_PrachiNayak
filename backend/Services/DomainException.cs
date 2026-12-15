namespace ExamSphere.Api.Services;

public sealed class DomainException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;

    public static DomainException BadRequest(string message) => new(StatusCodes.Status400BadRequest, message);
    public static DomainException Unauthorized(string message = "Email or password is incorrect.") => new(StatusCodes.Status401Unauthorized, message);
    public static DomainException Forbidden(string message = "You do not have access to this resource.") => new(StatusCodes.Status403Forbidden, message);
    public static DomainException NotFound(string message = "The requested resource was not found.") => new(StatusCodes.Status404NotFound, message);
    public static DomainException Conflict(string message) => new(StatusCodes.Status409Conflict, message);
}
