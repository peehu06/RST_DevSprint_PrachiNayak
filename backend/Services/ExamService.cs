using ExamSphere.Api.Data;
using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Services;

public sealed class ExamService(ApplicationDbContext db, TimeProvider timeProvider) : IExamService
{
    public async Task<IReadOnlyList<ExamStaffResponse>> GetAllAsync(
        bool? isPublished, UserRole role, int userId, CancellationToken cancellationToken)
    {
        var query = GetManageableExams(role, userId);
        if (isPublished.HasValue) query = query.Where(exam => exam.IsPublished == isPublished.Value);

        var exams = await query.OrderBy(exam => exam.StartsAtUtc).ThenBy(exam => exam.Id)
            .ToListAsync(cancellationToken);
        return exams.Select(ToResponse).ToList();
    }

    public async Task<ExamStaffResponse> GetByIdAsync(
        int examId, UserRole role, int userId, CancellationToken cancellationToken)
    {
        var exam = await GetManageableExams(role, userId)
            .SingleOrDefaultAsync(item => item.Id == examId, cancellationToken)
            ?? throw DomainException.NotFound("Examination was not found.");
        return ToResponse(exam);
    }

    public async Task<ExamStaffResponse> CreateAsync(
        ExamRequest request, UserRole role, int userId, CancellationToken cancellationToken)
    {
        EnsureManagerRole(role);
        var subject = await db.Subjects.SingleOrDefaultAsync(item => item.Id == request.SubjectId, cancellationToken)
            ?? throw DomainException.NotFound("Subject was not found.");
        EnsureSubjectAccess(subject, role, userId);
        if (!subject.IsActive) throw DomainException.Conflict("Examinations cannot be created for an inactive subject.");

        var (startsAtUtc, endsAtUtc) = GetWindow(request);
        var questions = await GetQuestionsForExamAsync(request.QuestionIds, subject.Id, cancellationToken);
        var totalMarks = GetTotalMarks(questions);
        ValidatePassingMarks(request.PassingMarks, totalMarks);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var exam = new Examination
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            Instructions = request.Instructions?.Trim() ?? string.Empty,
            SubjectId = subject.Id,
            Subject = subject,
            CreatedByUserId = userId,
            TotalMarks = totalMarks,
            PassingMarks = request.PassingMarks,
            StartsAtUtc = startsAtUtc,
            EndsAtUtc = endsAtUtc,
            DurationMinutes = request.DurationMinutes,
            CreatedAtUtc = now,
            Questions = BuildExamQuestions(questions, request.QuestionIds)
        };

        db.Examinations.Add(exam);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(exam);
    }

    public async Task<ExamStaffResponse> UpdateAsync(
        int examId, ExamRequest request, UserRole role, int userId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await PostgresRowLock.LockExaminationAsync(db, examId, cancellationToken))
        {
            throw DomainException.NotFound("Examination was not found.");
        }
        var exam = await GetTrackedManageableExamAsync(examId, role, userId, cancellationToken);
        await EnsureEditableAsync(exam, cancellationToken);

        var subject = await db.Subjects.SingleOrDefaultAsync(item => item.Id == request.SubjectId, cancellationToken)
            ?? throw DomainException.NotFound("Subject was not found.");
        EnsureSubjectAccess(subject, role, userId);
        if (!subject.IsActive) throw DomainException.Conflict("Examinations cannot use an inactive subject.");

        var (startsAtUtc, endsAtUtc) = GetWindow(request);
        var questions = await GetQuestionsForExamAsync(request.QuestionIds, subject.Id, cancellationToken);
        var totalMarks = GetTotalMarks(questions);
        ValidatePassingMarks(request.PassingMarks, totalMarks);

        db.ExamQuestions.RemoveRange(exam.Questions);
        exam.Title = request.Title.Trim();
        exam.Description = request.Description?.Trim() ?? string.Empty;
        exam.Instructions = request.Instructions?.Trim() ?? string.Empty;
        exam.SubjectId = subject.Id;
        exam.Subject = subject;
        exam.TotalMarks = totalMarks;
        exam.PassingMarks = request.PassingMarks;
        exam.StartsAtUtc = startsAtUtc;
        exam.EndsAtUtc = endsAtUtc;
        exam.DurationMinutes = request.DurationMinutes;
        exam.Questions = [];

        await db.SaveChangesAsync(cancellationToken);
        exam.Questions = BuildExamQuestions(questions, request.QuestionIds);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(exam);
    }

    public async Task<ExamStaffResponse> PublishAsync(
        int examId, UserRole role, int userId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await PostgresRowLock.LockExaminationAsync(db, examId, cancellationToken))
        {
            throw DomainException.NotFound("Examination was not found.");
        }

        EnsureManagerRole(role);
        var canManage = role == UserRole.Administrator || await db.Examinations
            .AnyAsync(item => item.Id == examId && item.Subject.OwnerUserId == userId, cancellationToken);
        if (!canManage) throw DomainException.NotFound("Examination was not found.");

        var questionIds = await db.ExamQuestions.Where(item => item.ExaminationId == examId)
            .OrderBy(item => item.SortOrder).Select(item => item.QuestionId).ToListAsync(cancellationToken);
        foreach (var questionId in questionIds)
        {
            if (!await PostgresRowLock.LockQuestionAsync(db, questionId, cancellationToken))
            {
                throw DomainException.Conflict("An examination question was removed before publication.");
            }
        }

        var exam = await GetTrackedManageableExamAsync(examId, role, userId, cancellationToken);
        if (exam.IsPublished)
        {
            await transaction.CommitAsync(cancellationToken);
            return ToResponse(exam);
        }
        if (!exam.Subject.IsActive) throw DomainException.Conflict("An examination for an inactive subject cannot be published.");
        if (exam.Questions.Count == 0) throw DomainException.Conflict("Add at least one question before publishing.");
        if (!exam.Assignments.Any(assignment => assignment.IsActive && assignment.Student.IsActive && assignment.Student.Role == UserRole.Student))
        {
            throw DomainException.Conflict("Assign at least one active student before publishing.");
        }

        foreach (var examQuestion in exam.Questions)
        {
            var question = examQuestion.Question;
            if (question.IsArchived || question.SubjectId != exam.SubjectId || !HasValidMcq(question))
            {
                throw DomainException.Conflict("Every examination question must be active, belong to its subject, and have four options with one correct answer.");
            }
        }

        exam.TotalMarks = GetTotalMarks(exam.Questions.Select(item => item.Question).ToList());
        ValidatePassingMarks(exam.PassingMarks, exam.TotalMarks);
        exam.IsPublished = true;
        exam.PublishedAtUtc ??= timeProvider.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(exam);
    }

    public async Task<ExamStaffResponse> UnpublishAsync(
        int examId, UserRole role, int userId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await PostgresRowLock.LockExaminationAsync(db, examId, cancellationToken))
        {
            throw DomainException.NotFound("Examination was not found.");
        }
        var exam = await GetTrackedManageableExamAsync(examId, role, userId, cancellationToken);
        if (await db.ExamAttempts.AnyAsync(item => item.ExaminationId == examId, cancellationToken))
        {
            throw DomainException.Conflict("An examination cannot be unpublished after an attempt has started.");
        }

        exam.IsPublished = false;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(exam);
    }

    public async Task<IReadOnlyList<AssignmentResponse>> SetAssignmentsAsync(
        int examId, AssignmentRequest request, UserRole role, int userId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await PostgresRowLock.LockExaminationAsync(db, examId, cancellationToken))
        {
            throw DomainException.NotFound("Examination was not found.");
        }
        var exam = await GetTrackedManageableExamAsync(examId, role, userId, cancellationToken);
        await EnsureEditableAsync(exam, cancellationToken);
        var requestedIds = request.StudentIds;
        if (requestedIds.Any(id => id <= 0) || requestedIds.Count != requestedIds.Distinct().Count())
        {
            throw DomainException.BadRequest("Student IDs must be positive and unique.");
        }

        var students = await db.Users
            .Where(student => requestedIds.Contains(student.Id) && student.IsActive && student.Role == UserRole.Student)
            .ToListAsync(cancellationToken);
        if (students.Count != requestedIds.Count)
        {
            throw DomainException.BadRequest("Every assigned ID must belong to an active Student account.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var requestedSet = requestedIds.ToHashSet();
        var existingByStudent = exam.Assignments.ToDictionary(assignment => assignment.StudentId);
        foreach (var assignment in exam.Assignments)
        {
            var shouldBeActive = requestedSet.Contains(assignment.StudentId);
            if (assignment.IsActive && !shouldBeActive) assignment.IsActive = false;
            if (!assignment.IsActive && shouldBeActive)
            {
                assignment.IsActive = true;
                assignment.AssignedByUserId = userId;
                assignment.AssignedAtUtc = now;
                assignment.Student = students.Single(student => student.Id == assignment.StudentId);
            }
        }

        foreach (var student in students.Where(student => !existingByStudent.ContainsKey(student.Id)))
        {
            exam.Assignments.Add(new ExamAssignment
            {
                Examination = exam,
                Student = student,
                AssignedByUserId = userId,
                AssignedAtUtc = now,
                IsActive = true
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return exam.Assignments.OrderBy(assignment => assignment.Student.FullName)
            .Select(ToAssignmentResponse).ToList();
    }

    public async Task<IReadOnlyList<AssignmentResponse>> GetAssignmentsAsync(
        int examId, UserRole role, int userId, CancellationToken cancellationToken)
    {
        var exam = await GetManageableExams(role, userId)
            .SingleOrDefaultAsync(item => item.Id == examId, cancellationToken)
            ?? throw DomainException.NotFound("Examination was not found.");
        return exam.Assignments.OrderBy(assignment => assignment.Student.FullName)
            .Select(ToAssignmentResponse).ToList();
    }

    private IQueryable<Examination> GetManageableExams(UserRole role, int userId)
    {
        EnsureManagerRole(role);
        var query = db.Examinations.AsNoTracking()
            .Include(exam => exam.Subject)
            .Include(exam => exam.Questions.OrderBy(question => question.SortOrder))
                .ThenInclude(question => question.Question)
            .Include(exam => exam.Assignments)
                .ThenInclude(assignment => assignment.Student);
        return role == UserRole.Administrator
            ? query
            : query.Where(exam => exam.Subject.OwnerUserId == userId);
    }

    private IQueryable<Examination> GetTrackedManageableExams(UserRole role, int userId)
    {
        EnsureManagerRole(role);
        var query = db.Examinations
            .Include(exam => exam.Subject)
            .Include(exam => exam.Questions.OrderBy(question => question.SortOrder))
                .ThenInclude(question => question.Question)
                    .ThenInclude(question => question.Options)
            .Include(exam => exam.Assignments)
                .ThenInclude(assignment => assignment.Student);
        return role == UserRole.Administrator
            ? query
            : query.Where(exam => exam.Subject.OwnerUserId == userId);
    }

    private async Task<Examination> GetTrackedManageableExamAsync(
        int examId, UserRole role, int userId, CancellationToken cancellationToken)
    {
        return await GetTrackedManageableExams(role, userId)
            .SingleOrDefaultAsync(exam => exam.Id == examId, cancellationToken)
            ?? throw DomainException.NotFound("Examination was not found.");
    }

    private async Task EnsureEditableAsync(Examination exam, CancellationToken cancellationToken)
    {
        if (exam.PublishedAtUtc.HasValue || exam.IsPublished ||
            await db.ExamAttempts.AnyAsync(attempt => attempt.ExaminationId == exam.Id, cancellationToken))
        {
            throw DomainException.Conflict("Examination content and assignments are locked after publication or an attempt.");
        }
    }

    private async Task<List<Question>> GetQuestionsForExamAsync(
        IReadOnlyCollection<int> questionIds, int subjectId, CancellationToken cancellationToken)
    {
        if (questionIds.Count == 0 || questionIds.Any(id => id <= 0) || questionIds.Count != questionIds.Distinct().Count())
        {
            throw DomainException.BadRequest("Select one or more unique, positive question IDs.");
        }

        var questions = await db.Questions
            .Where(question => questionIds.Contains(question.Id) && question.SubjectId == subjectId && !question.IsArchived)
            .ToListAsync(cancellationToken);
        if (questions.Count != questionIds.Count)
        {
            throw DomainException.BadRequest("Every selected question must be active and belong to the examination subject.");
        }

        return questions;
    }

    private static List<ExamQuestion> BuildExamQuestions(IReadOnlyList<Question> questions, IReadOnlyList<int> requestedIds)
    {
        var byId = questions.ToDictionary(question => question.Id);
        return requestedIds.Select((id, index) => new ExamQuestion
        {
            QuestionId = id,
            Question = byId[id],
            SortOrder = index + 1
        }).ToList();
    }

    private static decimal GetTotalMarks(IEnumerable<Question> questions)
    {
        var total = questions.Sum(question => question.Marks);
        if (total is <= 0 or > 999999.99m)
        {
            throw DomainException.BadRequest("Calculated examination marks are outside the supported range.");
        }
        return total;
    }

    private static void ValidatePassingMarks(decimal passingMarks, decimal totalMarks)
    {
        if (passingMarks < 0 || passingMarks > totalMarks)
        {
            throw DomainException.BadRequest("Passing marks must be between zero and the calculated total marks.");
        }
    }

    private static (DateTime StartsAtUtc, DateTime EndsAtUtc) GetWindow(ExamRequest request)
    {
        if (request.StartsAtUtc is null || request.EndsAtUtc is null)
        {
            throw DomainException.BadRequest("Examination start and end times are required.");
        }

        var startsAtUtc = request.StartsAtUtc.Value.UtcDateTime;
        var endsAtUtc = request.EndsAtUtc.Value.UtcDateTime;
        if (endsAtUtc <= startsAtUtc)
        {
            throw DomainException.BadRequest("Examination end time must be later than its start time.");
        }
        return (startsAtUtc, endsAtUtc);
    }

    private static bool HasValidMcq(Question question)
    {
        return question.Options.Count == 4 &&
            question.Options.Count(option => option.IsCorrect) == 1 &&
            question.Options.Select(option => option.Text.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 4;
    }

    private static void EnsureSubjectAccess(Subject subject, UserRole role, int userId)
    {
        ResourceAccessRules.EnsureManagerCanAccessOwnedResource(role, subject.OwnerUserId, userId);
    }

    private static void EnsureManagerRole(UserRole role)
    {
        if (role is not (UserRole.Administrator or UserRole.Examiner)) throw DomainException.Forbidden();
    }

    private static ExamStaffResponse ToResponse(Examination exam) => new(
        exam.Id,
        exam.Title,
        exam.Description,
        exam.Instructions,
        exam.SubjectId,
        exam.Subject.Name,
        exam.CreatedByUserId,
        exam.Questions.Sum(question => question.Question.Marks),
        exam.PassingMarks,
        exam.StartsAtUtc,
        exam.EndsAtUtc,
        exam.DurationMinutes,
        exam.IsPublished,
        exam.CreatedAtUtc,
        exam.PublishedAtUtc,
        exam.Questions.OrderBy(question => question.SortOrder)
            .Select(question => new ExamQuestionStaffResponse(
                question.QuestionId,
                question.Question.Text,
                question.Question.Marks,
                question.SortOrder))
            .ToList(),
        exam.Assignments.Count(assignment => assignment.IsActive));

    private static AssignmentResponse ToAssignmentResponse(ExamAssignment assignment) => new(
        assignment.Id,
        assignment.ExaminationId,
        assignment.StudentId,
        assignment.Student.FullName,
        assignment.Student.Email,
        assignment.IsActive,
        assignment.AssignedAtUtc);
}
