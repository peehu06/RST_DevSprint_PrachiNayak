using ExamSphere.Api.DTOs;
using ExamSphere.Api.Models;

namespace ExamSphere.Api.Interfaces;

public interface IUserService
{
    Task<IReadOnlyList<UserSummary>> GetAllAsync(UserRole? role, string? search, CancellationToken cancellationToken);
    Task<UserSummary> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<UserSummary> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken);
    Task<UserSummary> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken);
    Task SetActiveAsync(int id, bool isActive, int currentUserId, CancellationToken cancellationToken);
}
