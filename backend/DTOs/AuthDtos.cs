using System.ComponentModel.DataAnnotations;

namespace ExamSphere.Api.DTOs;

public sealed class LoginRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, MaxLength(256)]
    public string Password { get; init; } = string.Empty;
}

public sealed record CurrentUserResponse(int Id, string FullName, string Email, string Role);

public sealed record AuthResponse(
    string AccessToken,
    string TokenType,
    DateTime ExpiresAtUtc,
    CurrentUserResponse User);
