using System.ComponentModel.DataAnnotations;
using ExamSphere.Api.Models;

namespace ExamSphere.Api.DTOs;

public sealed class QuestionRequest
{
    [Range(1, int.MaxValue)]
    public int SubjectId { get; init; }

    [Required, MaxLength(2000)]
    public string Text { get; init; } = string.Empty;

    [Range(typeof(decimal), "0.01", "999999.99")]
    public decimal Marks { get; init; }

    public Difficulty Difficulty { get; init; }

    [Required]
    public List<QuestionOptionRequest> Options { get; init; } = [];
}

public sealed class QuestionOptionRequest
{
    [Required, MaxLength(500)]
    public string Text { get; init; } = string.Empty;

    public bool IsCorrect { get; init; }
}

public sealed record QuestionOptionStaffResponse(int Id, string Text, int SortOrder, bool IsCorrect);

public sealed record QuestionStaffResponse(
    int Id,
    int SubjectId,
    string Text,
    decimal Marks,
    string Difficulty,
    bool IsArchived,
    IReadOnlyList<QuestionOptionStaffResponse> Options,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);
