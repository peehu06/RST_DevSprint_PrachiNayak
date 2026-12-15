using System.ComponentModel.DataAnnotations;

namespace ExamSphere.Api.DTOs;

public sealed class SubjectRequest
{
    [Required, MaxLength(120)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; init; } = string.Empty;
}

public sealed record SubjectResponse(
    int Id,
    string Name,
    string Description,
    int OwnerUserId,
    bool IsActive,
    DateTime CreatedAtUtc);
