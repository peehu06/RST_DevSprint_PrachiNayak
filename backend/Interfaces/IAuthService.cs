using ExamSphere.Api.DTOs;

namespace ExamSphere.Api.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
}
