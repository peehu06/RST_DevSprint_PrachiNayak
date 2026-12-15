using ExamSphere.Api.DTOs;
using ExamSphere.Api.Models;

namespace ExamSphere.Api.Interfaces;

public interface IExamService
{
    Task<IReadOnlyList<ExamStaffResponse>> GetAllAsync(bool? isPublished, UserRole role, int userId, CancellationToken cancellationToken);
    Task<ExamStaffResponse> GetByIdAsync(int examId, UserRole role, int userId, CancellationToken cancellationToken);
    Task<ExamStaffResponse> CreateAsync(ExamRequest request, UserRole role, int userId, CancellationToken cancellationToken);
    Task<ExamStaffResponse> UpdateAsync(int examId, ExamRequest request, UserRole role, int userId, CancellationToken cancellationToken);
    Task<ExamStaffResponse> PublishAsync(int examId, UserRole role, int userId, CancellationToken cancellationToken);
    Task<ExamStaffResponse> UnpublishAsync(int examId, UserRole role, int userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<AssignmentResponse>> SetAssignmentsAsync(int examId, AssignmentRequest request, UserRole role, int userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<AssignmentResponse>> GetAssignmentsAsync(int examId, UserRole role, int userId, CancellationToken cancellationToken);
}
