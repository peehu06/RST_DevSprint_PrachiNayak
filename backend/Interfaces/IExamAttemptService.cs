using ExamSphere.Api.DTOs;
using ExamSphere.Api.Models;

namespace ExamSphere.Api.Interfaces;

public interface IExamAttemptService
{
    Task<IReadOnlyList<StudentExamSummary>> GetStudentExamsAsync(int studentId, CancellationToken cancellationToken);
    Task<StartAttemptResponse> StartAsync(int examId, int studentId, CancellationToken cancellationToken);
    Task<StudentAttemptResponse> GetByIdAsync(int attemptId, UserRole role, int userId, CancellationToken cancellationToken);
    Task<SavedAnswerResponse> SaveAnswerAsync(int attemptId, int questionId, int studentId, AnswerRequest? request, CancellationToken cancellationToken);
    Task<SubmissionReceipt> SubmitAsync(int attemptId, int studentId, CancellationToken cancellationToken);
    Task<int> FinalizeOverdueAttemptsAsync(CancellationToken cancellationToken);
}
