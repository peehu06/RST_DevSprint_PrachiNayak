namespace ExamSphere.Api.DTOs;

public sealed record AdminDashboardResponse(
    int TotalUsers,
    int ActiveUsers,
    int ActiveStudents,
    int ActiveExaminers,
    int TotalSubjects,
    int TotalQuestions,
    int TotalExaminations,
    int PublishedExaminations,
    int ActiveAttempts,
    int ResultsPendingPublication);

public sealed record ExaminerDashboardResponse(
    int OwnedSubjects,
    int QuestionCount,
    int TotalExaminations,
    int PublishedExaminations,
    int ActiveAttempts,
    int ResultsPendingPublication);

public sealed record StudentDashboardResponse(
    int AssignedExaminations,
    int UpcomingExaminations,
    int ActiveAttempts,
    int CompletedAttempts,
    int PublishedResults);
