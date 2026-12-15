using ExamSphere.Api.Data;
using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Services;

public sealed class DashboardService(ApplicationDbContext db, TimeProvider timeProvider) : IDashboardService
{
    public async Task<AdminDashboardResponse> GetAdminAsync(CancellationToken cancellationToken)
    {
        return new AdminDashboardResponse(
            await db.Users.CountAsync(cancellationToken),
            await db.Users.CountAsync(user => user.IsActive, cancellationToken),
            await db.Users.CountAsync(user => user.IsActive && user.Role == UserRole.Student, cancellationToken),
            await db.Users.CountAsync(user => user.IsActive && user.Role == UserRole.Examiner, cancellationToken),
            await db.Subjects.CountAsync(cancellationToken),
            await db.Questions.CountAsync(question => !question.IsArchived, cancellationToken),
            await db.Examinations.CountAsync(cancellationToken),
            await db.Examinations.CountAsync(exam => exam.IsPublished, cancellationToken),
            await db.ExamAttempts.CountAsync(attempt => attempt.Status == AttemptStatus.Active, cancellationToken),
            await db.ExamResults.CountAsync(result => !result.IsPublished, cancellationToken));
    }

    public async Task<ExaminerDashboardResponse> GetExaminerAsync(int examinerId, CancellationToken cancellationToken)
    {
        var ownedSubjects = db.Subjects.Where(subject => subject.OwnerUserId == examinerId);
        var ownedExams = db.Examinations.Where(exam => exam.Subject.OwnerUserId == examinerId);
        return new ExaminerDashboardResponse(
            await ownedSubjects.CountAsync(cancellationToken),
            await db.Questions.CountAsync(question => question.Subject.OwnerUserId == examinerId && !question.IsArchived, cancellationToken),
            await ownedExams.CountAsync(cancellationToken),
            await ownedExams.CountAsync(exam => exam.IsPublished, cancellationToken),
            await db.ExamAttempts.CountAsync(attempt => attempt.Examination.Subject.OwnerUserId == examinerId && attempt.Status == AttemptStatus.Active, cancellationToken),
            await db.ExamResults.CountAsync(result => result.ExamAttempt.Examination.Subject.OwnerUserId == examinerId && !result.IsPublished, cancellationToken));
    }

    public async Task<StudentDashboardResponse> GetStudentAsync(int studentId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var assignments = db.ExamAssignments.Where(assignment => assignment.StudentId == studentId &&
            assignment.IsActive && assignment.Examination.IsPublished && assignment.Examination.Subject.IsActive);
        return new StudentDashboardResponse(
            await assignments.CountAsync(cancellationToken),
            await assignments.CountAsync(assignment => assignment.Examination.StartsAtUtc > now, cancellationToken),
            await db.ExamAttempts.CountAsync(attempt => attempt.StudentId == studentId && attempt.Status == AttemptStatus.Active, cancellationToken),
            await db.ExamAttempts.CountAsync(attempt => attempt.StudentId == studentId && attempt.Status != AttemptStatus.Active, cancellationToken),
            await db.ExamResults.CountAsync(result => result.ExamAttempt.StudentId == studentId && result.IsPublished, cancellationToken));
    }
}
