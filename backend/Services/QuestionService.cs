using ExamSphere.Api.Data;
using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Services;

public sealed class QuestionService(ApplicationDbContext db, TimeProvider timeProvider) : IQuestionService
{
    public async Task<IReadOnlyList<QuestionStaffResponse>> GetAllAsync(
        int? subjectId, Difficulty? difficulty, string? search, UserRole role, int userId, CancellationToken cancellationToken)
    {
        var query = db.Questions.AsNoTracking().Include(x => x.Options).Include(x => x.Subject).AsQueryable();
        query = query.Where(x => !x.IsArchived);
        if (role != UserRole.Administrator) query = query.Where(x => x.Subject.OwnerUserId == userId);
        if (subjectId.HasValue) query = query.Where(x => x.SubjectId == subjectId.Value);
        if (difficulty.HasValue) query = query.Where(x => x.Difficulty == difficulty.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Text.Contains(term));
        }

        var questions = await query.OrderBy(x => x.SubjectId).ThenBy(x => x.Id).ToListAsync(cancellationToken);
        return questions.Select(ToResponse).ToList();
    }

    public async Task<QuestionStaffResponse> GetByIdAsync(int id, UserRole role, int userId, CancellationToken cancellationToken)
    {
        var question = await db.Questions.AsNoTracking().Include(x => x.Options).Include(x => x.Subject)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw DomainException.NotFound("Question was not found.");
        EnsureSubjectOwner(question.Subject, role, userId);
        return ToResponse(question);
    }

    public async Task<QuestionStaffResponse> CreateAsync(QuestionRequest request, UserRole role, int userId, CancellationToken cancellationToken)
    {
        McqQuestionRules.Validate(request);
        var subject = await GetManageableSubjectAsync(request.SubjectId, role, userId, cancellationToken);
        if (!subject.IsActive) throw DomainException.Conflict("Questions cannot be added to an inactive subject.");

        var question = new Question
        {
            SubjectId = subject.Id,
            CreatedByUserId = userId,
            Text = request.Text.Trim(),
            Marks = request.Marks,
            Difficulty = request.Difficulty,
            CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime,
            Options = BuildOptions(request.Options)
        };
        db.Questions.Add(question);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(question);
    }

    public async Task<QuestionStaffResponse> UpdateAsync(int id, QuestionRequest request, UserRole role, int userId, CancellationToken cancellationToken)
    {
        McqQuestionRules.Validate(request);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await PostgresRowLock.LockQuestionAsync(db, id, cancellationToken))
        {
            throw DomainException.NotFound("Question was not found.");
        }
        var question = await db.Questions.Include(x => x.Options).Include(x => x.Subject)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw DomainException.NotFound("Question was not found.");
        EnsureSubjectOwner(question.Subject, role, userId);
        if (question.IsArchived) throw DomainException.Conflict("Archived questions cannot be changed.");
        if (await IsLockedAsync(question.Id, cancellationToken))
        {
            throw DomainException.Conflict("This question is locked because an exam is published or has an attempt.");
        }

        var subject = await GetManageableSubjectAsync(request.SubjectId, role, userId, cancellationToken);
        if (!subject.IsActive) throw DomainException.Conflict("Questions cannot be moved to an inactive subject.");

        question.SubjectId = subject.Id;
        question.Text = request.Text.Trim();
        question.Marks = request.Marks;
        question.Difficulty = request.Difficulty;
        question.UpdatedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        db.QuestionOptions.RemoveRange(question.Options);
        question.Options = BuildOptions(request.Options);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(question);
    }

    public async Task ArchiveAsync(int id, UserRole role, int userId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await PostgresRowLock.LockQuestionAsync(db, id, cancellationToken))
        {
            throw DomainException.NotFound("Question was not found.");
        }
        var question = await db.Questions.Include(x => x.Subject)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw DomainException.NotFound("Question was not found.");
        EnsureSubjectOwner(question.Subject, role, userId);
        if (await db.ExamQuestions.AnyAsync(x => x.QuestionId == id, cancellationToken))
        {
            throw DomainException.Conflict("Remove this question from draft exams before archiving it.");
        }

        question.IsArchived = true;
        question.UpdatedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<Subject> GetManageableSubjectAsync(int subjectId, UserRole role, int userId, CancellationToken cancellationToken)
    {
        var subject = await db.Subjects.SingleOrDefaultAsync(x => x.Id == subjectId, cancellationToken)
            ?? throw DomainException.NotFound("Subject was not found.");
        EnsureSubjectOwner(subject, role, userId);
        return subject;
    }

    private static void EnsureSubjectOwner(Subject subject, UserRole role, int userId)
    {
        ResourceAccessRules.EnsureManagerCanAccessOwnedResource(role, subject.OwnerUserId, userId);
    }

    private async Task<bool> IsLockedAsync(int questionId, CancellationToken cancellationToken)
    {
        return await db.ExamQuestions.AnyAsync(
            x => x.QuestionId == questionId &&
                (x.Examination.PublishedAtUtc != null || db.ExamAttempts.Any(a => a.ExaminationId == x.ExaminationId)),
            cancellationToken);
    }

    private static List<QuestionOption> BuildOptions(IReadOnlyList<QuestionOptionRequest> options) => options
        .Select((option, index) => new QuestionOption
        {
            Text = option.Text.Trim(),
            IsCorrect = option.IsCorrect,
            SortOrder = index
        })
        .ToList();

    private static QuestionStaffResponse ToResponse(Question question) => new(
        question.Id,
        question.SubjectId,
        question.Text,
        question.Marks,
        question.Difficulty.ToString(),
        question.IsArchived,
        question.Options.OrderBy(x => x.SortOrder)
            .Select(x => new QuestionOptionStaffResponse(x.Id, x.Text, x.SortOrder, x.IsCorrect))
            .ToList(),
        question.CreatedAtUtc,
        question.UpdatedAtUtc);
}
