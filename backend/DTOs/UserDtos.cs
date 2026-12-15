using System.ComponentModel.DataAnnotations;
using ExamSphere.Api.Models;

namespace ExamSphere.Api.DTOs;

public sealed class CreateUserRequest
{
    [Required, MaxLength(120)]
    public string FullName { get; init; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, MinLength(8), MaxLength(256)]
    public string Password { get; init; } = string.Empty;

    public UserRole Role { get; init; }
}

public sealed class UpdateUserRequest
{
    [Required, MaxLength(120)]
    public string FullName { get; init; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    public UserRole Role { get; init; }

    [MinLength(8), MaxLength(256)]
    public string? NewPassword { get; init; }
}

public sealed record UserSummary(
    int Id,
    string FullName,
    string Email,
    string Role,
    bool IsActive,
    DateTime CreatedAtUtc);
