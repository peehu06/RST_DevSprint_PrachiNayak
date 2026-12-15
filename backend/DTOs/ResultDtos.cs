namespace ExamSphere.Api.DTOs;

public sealed record ResultResponse(
    int Id,
    int ExamAttemptId,
    int ExaminationId,
    string ExamTitle,
    int StudentId,
    string StudentFullName,
    decimal TotalMarks,
    decimal ObtainedMarks,
    decimal Percentage,
    int CorrectAnswers,
    int IncorrectAnswers,
    int UnansweredQuestions,
    bool IsPassed,
    bool IsPublished,
    DateTime SubmittedAtUtc,
    string SubmissionMode,
    DateTime CalculatedAtUtc);
