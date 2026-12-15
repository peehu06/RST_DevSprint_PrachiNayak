using ExamSphere.Api.Data;
using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Services;

public sealed class MonitoringService(
    ApplicationDbContext db,
    IExamAttemptService attemptService,
    TimeProvider timeProvider) : IMonitoringService
{
    public async Task<IReadOnlyList<ActivityLogResponse>> GetForExamAsync(
        int examId, int? studentId, UserRole role, int userId, CancellationToken cancellationToken)
    {
        if (role is not (UserRole.Administrator or UserRole.Examiner)) throw DomainException.Forbidden();
        var canManage = role == UserRole.Administrator || await db.Examinations.AsNoTracking()
            .AnyAsync(exam => exam.Id == examId && exam.Subject.OwnerUserId == userId, cancellationToken);
        if (!canManage) throw DomainException.NotFound("Examination activity was not found.");

        var query = db.ExamActivityLogs.AsNoTracking()
            .Where(log => log.ExamAttempt.ExaminationId == examId);
        if (studentId.HasValue) query = query.Where(log => log.ExamAttempt.StudentId == studentId.Value);
        var logs = await query.Include(log => log.ExamAttempt).ThenInclude(attempt => attempt.Student)
            .OrderByDescending(log => log.ReceivedAtUtc)
            .Select(log => new ActivityLogResponse(
                log.Id,
                log.ExamAttempt.ExaminationId,
                log.ExamAttemptId,
                log.ExamAttempt.StudentId,
                log.ExamAttempt.Student.FullName,
                log.EventType.ToString(),
                log.ReceivedAtUtc,
                log.WarningShown))
            .ToListAsync(cancellationToken);
        return logs;
    }

    public async Task<ActivityLogResponse> RecordAsync(
        int attemptId, int studentId, ActivityRequest request, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.EventType)) throw DomainException.BadRequest("Unsupported browser activity event.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await PostgresRowLock.LockAttemptAsync(db, attemptId, cancellationToken))
        {
            throw DomainException.NotFound("Examination attempt was not found.");
        }

        var attempt = await db.ExamAttempts.Include(item => item.Examination).Include(item => item.Student)
            .SingleOrDefaultAsync(item => item.Id == attemptId, cancellationToken)
            ?? throw DomainException.NotFound("Examination attempt was not found.");
        if (attempt.StudentId != studentId) throw DomainException.NotFound("Examination attempt was not found.");
        if (attempt.Status != AttemptStatus.Active) throw DomainException.Conflict("Monitoring events are accepted only during an active attempt.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (!ExamRules.IsBeforeDeadline(now, attempt.DeadlineAtUtc))
        {
            await transaction.CommitAsync(cancellationToken);
            await attemptService.GetByIdAsync(attemptId, UserRole.Student, studentId, cancellationToken);
            throw DomainException.Conflict("This examination attempt has reached its deadline.");
        }

        var log = new ExamActivityLog
        {
            ExamAttemptId = attemptId,
            ExamAttempt = attempt,
            EventType = request.EventType,
            WarningShown = request.WarningShown,
            ReceivedAtUtc = now
        };
        db.ExamActivityLogs.Add(log);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ActivityLogResponse(
            log.Id,
            attempt.ExaminationId,
            attemptId,
            studentId,
            attempt.Student.FullName,
            log.EventType.ToString(),
            now,
            log.WarningShown);
    }
}
