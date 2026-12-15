using ExamSphere.Api.DTOs;
using ExamSphere.Api.Models;

namespace ExamSphere.Api.Interfaces;

public interface IResultService
{
    Task<IReadOnlyList<ResultResponse>> GetAllAsync(UserRole role, int userId, CancellationToken cancellationToken);
    Task<ResultResponse> GetForAttemptAsync(int attemptId, UserRole role, int userId, CancellationToken cancellationToken);
    Task<ResultResponse> PublishAsync(int resultId, UserRole role, int userId, CancellationToken cancellationToken);
}
