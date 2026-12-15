using ExamSphere.Api.DTOs;
using ExamSphere.Api.Models;

namespace ExamSphere.Api.Interfaces;

public interface IQuestionService
{
    Task<IReadOnlyList<QuestionStaffResponse>> GetAllAsync(int? subjectId, Difficulty? difficulty, string? search, UserRole role, int userId, CancellationToken cancellationToken);
    Task<QuestionStaffResponse> GetByIdAsync(int id, UserRole role, int userId, CancellationToken cancellationToken);
    Task<QuestionStaffResponse> CreateAsync(QuestionRequest request, UserRole role, int userId, CancellationToken cancellationToken);
    Task<QuestionStaffResponse> UpdateAsync(int id, QuestionRequest request, UserRole role, int userId, CancellationToken cancellationToken);
    Task ArchiveAsync(int id, UserRole role, int userId, CancellationToken cancellationToken);
}
