using ExamSphere.Api.Data;
using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Services;

public sealed class ResultService(ApplicationDbContext db) : IResultService
{
    public async Task<IReadOnlyList<ResultResponse>> GetAllAsync(
        UserRole role, int userId, CancellationToken cancellationToken)
    {
        var query = IncludeResultGraph(db.ExamResults.AsNoTracking());
        query = role switch
        {
            UserRole.Administrator => query,
            UserRole.Examiner => query.Where(result => result.ExamAttempt.Examination.Subject.OwnerUserId == userId),
            UserRole.Student => query.Where(result => result.ExamAttempt.StudentId == userId && result.IsPublished),
            _ => throw DomainException.Forbidden()
        };

        var results = await query.OrderByDescending(result => result.CalculatedAtUtc)
            .ToListAsync(cancellationToken);
        return results.Select(ToResponse).ToList();
    }

    public async Task<ResultResponse> GetForAttemptAsync(
        int attemptId, UserRole role, int userId, CancellationToken cancellationToken)
    {
        var result = await IncludeResultGraph(db.ExamResults.AsNoTracking())
            .SingleOrDefaultAsync(item => item.ExamAttemptId == attemptId, cancellationToken)
            ?? throw DomainException.NotFound("Examination result was not found.");
        EnsureCanRead(result, role, userId);
        return ToResponse(result);
    }

    public async Task<ResultResponse> PublishAsync(
        int resultId, UserRole role, int userId, CancellationToken cancellationToken)
    {
        if (role is not (UserRole.Administrator or UserRole.Examiner)) throw DomainException.Forbidden();
        var result = await IncludeResultGraph(db.ExamResults)
            .SingleOrDefaultAsync(item => item.Id == resultId, cancellationToken)
            ?? throw DomainException.NotFound("Examination result was not found.");
        if (role == UserRole.Examiner && result.ExamAttempt.Examination.Subject.OwnerUserId != userId)
        {
            throw DomainException.NotFound("Examination result was not found.");
        }

        result.IsPublished = true;
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(result);
    }

    private static IQueryable<ExamResult> IncludeResultGraph(IQueryable<ExamResult> query) => query
        .Include(result => result.ExamAttempt)
            .ThenInclude(attempt => attempt.Examination)
                .ThenInclude(exam => exam.Subject)
        .Include(result => result.ExamAttempt)
            .ThenInclude(attempt => attempt.Student);

    private static void EnsureCanRead(ExamResult result, UserRole role, int userId)
    {
        ResourceAccessRules.EnsureResultReadAccess(
            role,
            result.ExamAttempt.StudentId,
            result.ExamAttempt.Examination.Subject.OwnerUserId,
            userId,
            result.IsPublished);
    }

    private static ResultResponse ToResponse(ExamResult result)
    {
        var attempt = result.ExamAttempt;
        return new ResultResponse(
            result.Id,
            result.ExamAttemptId,
            attempt.ExaminationId,
            attempt.Examination.Title,
            attempt.StudentId,
            attempt.Student.FullName,
            result.TotalMarks,
            result.ObtainedMarks,
            result.Percentage,
            result.CorrectAnswers,
            result.IncorrectAnswers,
            result.UnansweredQuestions,
            result.IsPassed,
            result.IsPublished,
            attempt.SubmittedAtUtc ?? result.CalculatedAtUtc,
            attempt.SubmissionMode?.ToString() ?? "Automatic",
            result.CalculatedAtUtc);
    }
}
