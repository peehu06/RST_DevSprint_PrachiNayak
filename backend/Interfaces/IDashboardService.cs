using ExamSphere.Api.DTOs;

namespace ExamSphere.Api.Interfaces;

public interface IDashboardService
{
    Task<AdminDashboardResponse> GetAdminAsync(CancellationToken cancellationToken);
    Task<ExaminerDashboardResponse> GetExaminerAsync(int examinerId, CancellationToken cancellationToken);
    Task<StudentDashboardResponse> GetStudentAsync(int studentId, CancellationToken cancellationToken);
}
