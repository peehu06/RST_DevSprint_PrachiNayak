using System.ComponentModel.DataAnnotations;

namespace ExamSphere.Api.DTOs;

public sealed class AnswerRequest
{
    [Range(1, int.MaxValue)]
    public int? SelectedOptionId { get; init; }
}

public sealed record StudentExamSummary(
    int ExamId,
    string Title,
    string SubjectName,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    int? DurationMinutes,
    int QuestionCount,
    decimal TotalMarks,
    int? AttemptId,
    string? AttemptStatus,
    DateTime? DeadlineAtUtc);

public sealed record StudentOptionResponse(int Id, string Text, int SortOrder);

public sealed record StudentAttemptQuestionResponse(
    int QuestionId,
    string Text,
    decimal Marks,
    int SortOrder,
    IReadOnlyList<StudentOptionResponse> Options,
    int? SelectedOptionId,
    DateTime? AnswerUpdatedAtUtc);

public sealed record StudentAttemptResponse(
    int AttemptId,
    int ExaminationId,
    int StudentId,
    string ExamTitle,
    string Instructions,
    string SubjectName,
    decimal TotalMarks,
    decimal PassingMarks,
    DateTime ServerNowUtc,
    DateTime StartedAtUtc,
    DateTime DeadlineAtUtc,
    string Status,
    IReadOnlyList<StudentAttemptQuestionResponse> Questions);

public sealed record StartAttemptResponse(StudentAttemptResponse Attempt, bool Created);

public sealed record SavedAnswerResponse(int QuestionId, int? SelectedOptionId, DateTime SavedAtUtc);

public sealed record SubmissionReceipt(
    int AttemptId,
    string Status,
    string SubmissionMode,
    DateTime SubmittedAtUtc,
    bool ResultPublished);
