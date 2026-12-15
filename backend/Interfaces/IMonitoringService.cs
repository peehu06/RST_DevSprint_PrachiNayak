using ExamSphere.Api.DTOs;
using ExamSphere.Api.Models;

namespace ExamSphere.Api.Interfaces;

public interface IMonitoringService
{
    Task<IReadOnlyList<ActivityLogResponse>> GetForExamAsync(int examId, int? studentId, UserRole role, int userId, CancellationToken cancellationToken);
    Task<ActivityLogResponse> RecordAsync(int attemptId, int studentId, ActivityRequest request, CancellationToken cancellationToken);
}
