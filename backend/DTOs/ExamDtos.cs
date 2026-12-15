using System.ComponentModel.DataAnnotations;

namespace ExamSphere.Api.DTOs;

public sealed class ExamRequest
{
    [Required, StringLength(160, MinimumLength = 3)]
    public string Title { get; init; } = string.Empty;

    [MaxLength(3000)]
    public string? Description { get; init; }

    [MaxLength(3000)]
    public string? Instructions { get; init; }

    [Range(1, int.MaxValue)]
    public int SubjectId { get; init; }

    [Required, MinLength(1)]
    public List<int> QuestionIds { get; init; } = [];

    [Range(typeof(decimal), "0", "999999.99")]
    public decimal PassingMarks { get; init; }

    [Required]
    public DateTimeOffset? StartsAtUtc { get; init; }

    [Required]
    public DateTimeOffset? EndsAtUtc { get; init; }

    [Range(1, int.MaxValue)]
    public int? DurationMinutes { get; init; }
}

public sealed class AssignmentRequest
{
    [Required]
    public List<int> StudentIds { get; init; } = [];
}

public sealed record ExamQuestionStaffResponse(int QuestionId, string Text, decimal Marks, int SortOrder);

public sealed record ExamStaffResponse(
    int Id,
    string Title,
    string Description,
    string Instructions,
    int SubjectId,
    string SubjectName,
    int CreatedByUserId,
    decimal TotalMarks,
    decimal PassingMarks,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    int? DurationMinutes,
    bool IsPublished,
    DateTime CreatedAtUtc,
    DateTime? PublishedAtUtc,
    IReadOnlyList<ExamQuestionStaffResponse> Questions,
    int ActiveAssignmentCount);

public sealed record AssignmentResponse(
    int Id,
    int ExaminationId,
    int StudentId,
    string StudentFullName,
    string StudentEmail,
    bool IsActive,
    DateTime AssignedAtUtc);
