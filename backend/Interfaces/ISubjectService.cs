using ExamSphere.Api.DTOs;
using ExamSphere.Api.Models;

namespace ExamSphere.Api.Interfaces;

public interface ISubjectService
{
    Task<IReadOnlyList<SubjectResponse>> GetAllAsync(UserRole role, int userId, CancellationToken cancellationToken);
    Task<SubjectResponse> GetByIdAsync(int id, UserRole role, int userId, CancellationToken cancellationToken);
    Task<SubjectResponse> CreateAsync(SubjectRequest request, UserRole role, int userId, CancellationToken cancellationToken);
    Task<SubjectResponse> UpdateAsync(int id, SubjectRequest request, UserRole role, int userId, CancellationToken cancellationToken);
    Task DeactivateAsync(int id, UserRole role, int userId, CancellationToken cancellationToken);
}
