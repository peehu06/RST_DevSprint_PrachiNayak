using ExamSphere.Api.Data;
using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ExamSphere.Api.Services;

public sealed class ExamAttemptService(
    ApplicationDbContext db,
    TimeProvider timeProvider,
    ILogger<ExamAttemptService> logger) : IExamAttemptService
{
    public async Task<IReadOnlyList<StudentExamSummary>> GetStudentExamsAsync(
        int studentId, CancellationToken cancellationToken)
    {
        var exams = await db.ExamAssignments.AsNoTracking()
            .Where(assignment => assignment.StudentId == studentId && assignment.IsActive &&
                assignment.Examination.IsPublished && assignment.Examination.Subject.IsActive)
            .OrderBy(assignment => assignment.Examination.StartsAtUtc)
            .Select(assignment => new
            {
                assignment.ExaminationId,
                assignment.Examination.Title,
                SubjectName = assignment.Examination.Subject.Name,
                assignment.Examination.StartsAtUtc,
                assignment.Examination.EndsAtUtc,
                assignment.Examination.DurationMinutes,
                QuestionCount = assignment.Examination.Questions.Count,
                assignment.Examination.TotalMarks
            })
            .ToListAsync(cancellationToken);

        if (exams.Count == 0) return [];
        var examIds = exams.Select(exam => exam.ExaminationId).ToList();
        var attempts = await db.ExamAttempts.AsNoTracking()
            .Where(attempt => attempt.StudentId == studentId && examIds.Contains(attempt.ExaminationId))
            .Select(attempt => new
            {
                attempt.ExaminationId,
                attempt.Id,
                attempt.Status,
                attempt.DeadlineAtUtc
            })
            .ToDictionaryAsync(attempt => attempt.ExaminationId, cancellationToken);

        return exams.Select(exam =>
        {
            attempts.TryGetValue(exam.ExaminationId, out var attempt);
            return new StudentExamSummary(
                exam.ExaminationId,
                exam.Title,
                exam.SubjectName,
                exam.StartsAtUtc,
                exam.EndsAtUtc,
                exam.DurationMinutes,
                exam.QuestionCount,
                exam.TotalMarks,
                attempt?.Id,
                attempt?.Status.ToString(),
                attempt?.DeadlineAtUtc);
        }).ToList();
    }

    public async Task<StartAttemptResponse> StartAsync(
        int examId, int studentId, CancellationToken cancellationToken)
    {
        try
        {
            var response = await StartWithinTransactionAsync(examId, studentId, cancellationToken);
            logger.LogInformation(
                "Exam attempt start completed for exam {ExamId}, student {StudentId}, attempt {AttemptId}; created {Created}.",
                examId, studentId, response.Attempt.AttemptId, response.Created);
            return response;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            db.ChangeTracker.Clear();
            var response = await ResumeAfterConcurrentStartAsync(examId, studentId, cancellationToken);
            logger.LogInformation(
                "Concurrent exam attempt start resumed attempt {AttemptId} for exam {ExamId} and student {StudentId}.",
                response.Attempt.AttemptId, examId, studentId);
            return response;
        }
    }

    public async Task<StudentAttemptResponse> GetByIdAsync(
        int attemptId, UserRole role, int userId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var attempt = await LockAndLoadAttemptAsync(attemptId, cancellationToken)
            ?? throw DomainException.NotFound("Examination attempt was not found.");
        EnsureReadAccess(attempt, role, userId);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (attempt.Status == AttemptStatus.Active && !ExamRules.IsBeforeDeadline(now, attempt.DeadlineAtUtc))
        {
            FinalizeLockedAttempt(attempt, SubmissionMode.Automatic, now);
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return ToAttemptResponse(attempt, attempt.Examination, now);
    }

    public async Task<SavedAnswerResponse> SaveAnswerAsync(
        int attemptId, int questionId, int studentId, AnswerRequest? request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var attempt = await LockAndLoadAttemptAsync(attemptId, cancellationToken)
            ?? throw DomainException.NotFound("Examination attempt was not found.");
        if (attempt.StudentId != studentId) throw DomainException.NotFound("Examination attempt was not found.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (attempt.Status == AttemptStatus.Active && !ExamRules.IsBeforeDeadline(now, attempt.DeadlineAtUtc))
        {
            FinalizeLockedAttempt(attempt, SubmissionMode.Automatic, now);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            throw DomainException.Conflict("The answer arrived at or after the examination deadline.");
        }

        if (attempt.Status != AttemptStatus.Active)
        {
            throw DomainException.Conflict("Finalized examination attempts cannot be changed.");
        }

        var examQuestion = attempt.Examination.Questions.SingleOrDefault(item => item.QuestionId == questionId)
            ?? throw DomainException.BadRequest("The question does not belong to this examination attempt.");
        var selectedOptionId = request?.SelectedOptionId;
        var selectedOption = selectedOptionId is null
            ? null
            : examQuestion.Question.Options.SingleOrDefault(option => option.Id == selectedOptionId.Value)
                ?? throw DomainException.BadRequest("The selected option does not belong to this examination question.");
        if (selectedOption is not null)
        {
            ExamEvaluationRules.EnsureOptionBelongsToQuestion(questionId, selectedOption.QuestionId);
        }

        var answer = attempt.Answers.SingleOrDefault(item => item.QuestionId == questionId);
        if (answer is null)
        {
            answer = new StudentAnswer
            {
                ExamAttempt = attempt,
                Question = examQuestion.Question,
                SelectedOption = selectedOption,
                SelectedOptionId = selectedOptionId,
                UpdatedAtUtc = now
            };
            db.StudentAnswers.Add(answer);
        }
        else
        {
            answer.SelectedOption = selectedOption;
            answer.SelectedOptionId = selectedOptionId;
            answer.UpdatedAtUtc = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation(
            "Saved answer for examination attempt {AttemptId}, question {QuestionId}.",
            attemptId, questionId);
        return new SavedAnswerResponse(questionId, selectedOptionId, now);
    }

    public async Task<SubmissionReceipt> SubmitAsync(
        int attemptId, int studentId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var attempt = await LockAndLoadAttemptAsync(attemptId, cancellationToken)
            ?? throw DomainException.NotFound("Examination attempt was not found.");
        if (attempt.StudentId != studentId) throw DomainException.NotFound("Examination attempt was not found.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (attempt.Status == AttemptStatus.Active)
        {
            var mode = ExamRules.IsBeforeDeadline(now, attempt.DeadlineAtUtc)
                ? SubmissionMode.Manual
                : SubmissionMode.Automatic;
            FinalizeLockedAttempt(attempt, mode, now);
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation(
            "Exam attempt {AttemptId} submission returned status {AttemptStatus} with mode {SubmissionMode}.",
            attemptId, attempt.Status, attempt.SubmissionMode);
        return ToSubmissionReceipt(attempt);
    }

    public async Task<int> FinalizeOverdueAttemptsAsync(CancellationToken cancellationToken)
    {
        var finalizedCount = 0;
        while (!cancellationToken.IsCancellationRequested)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            var overdueIds = await db.ExamAttempts.AsNoTracking()
                .Where(attempt => attempt.Status == AttemptStatus.Active && attempt.DeadlineAtUtc <= now)
                .OrderBy(attempt => attempt.DeadlineAtUtc)
                .Select(attempt => attempt.Id)
                .Take(100)
                .ToListAsync(cancellationToken);
            if (overdueIds.Count == 0) break;

            foreach (var attemptId in overdueIds)
            {
                if (await FinalizeIfStillOverdueAsync(attemptId, cancellationToken)) finalizedCount++;
            }
            if (overdueIds.Count < 100) break;
        }

        return finalizedCount;
    }

    private async Task<StartAttemptResponse> StartWithinTransactionAsync(
        int examId, int studentId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await PostgresRowLock.LockExaminationAsync(db, examId, cancellationToken))
        {
            throw DomainException.NotFound("Examination was not found.");
        }

        var hasActiveAssignment = await db.ExamAssignments.AnyAsync(assignment =>
            assignment.ExaminationId == examId && assignment.StudentId == studentId && assignment.IsActive,
            cancellationToken);
        if (!hasActiveAssignment) throw DomainException.NotFound("No assigned examination was found.");

        var exam = await db.Examinations.AsNoTracking()
            .Include(item => item.Subject)
            .Include(item => item.Questions.OrderBy(question => question.SortOrder))
                .ThenInclude(question => question.Question)
                    .ThenInclude(question => question.Options)
            .AsSplitQuery()
            .SingleOrDefaultAsync(item => item.Id == examId, cancellationToken)
            ?? throw DomainException.NotFound("Examination was not found.");

        var existingId = await PostgresRowLock.LockAttemptForStudentAsync(db, examId, studentId, cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (existingId.HasValue)
        {
            var existingAttempt = await LoadAttemptGraphAsync(existingId.Value, cancellationToken);
            if (existingAttempt.Status == AttemptStatus.Active && !ExamRules.IsBeforeDeadline(now, existingAttempt.DeadlineAtUtc))
            {
                FinalizeLockedAttempt(existingAttempt, SubmissionMode.Automatic, now);
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                throw DomainException.Conflict("The existing examination attempt has reached its deadline.");
            }
            if (existingAttempt.Status != AttemptStatus.Active)
            {
                throw DomainException.Conflict("A finalized examination attempt cannot be reopened.");
            }

            await transaction.CommitAsync(cancellationToken);
            return new StartAttemptResponse(ToAttemptResponse(existingAttempt, existingAttempt.Examination, now), false);
        }

        ExamRules.EnsureEligibleToStart(now, exam.StartsAtUtc, exam.EndsAtUtc, exam.IsPublished, hasActiveAssignment);
        if (!exam.Subject.IsActive) throw DomainException.Conflict("This examination's subject is inactive.");
        if (exam.Questions.Count == 0) throw DomainException.Conflict("This examination has no available questions.");

        var attempt = new ExamAttempt
        {
            ExaminationId = examId,
            StudentId = studentId,
            Status = AttemptStatus.Active,
            StartedAtUtc = now,
            DeadlineAtUtc = ExamRules.CalculateDeadline(now, exam.EndsAtUtc, exam.DurationMinutes)
        };
        db.ExamAttempts.Add(attempt);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new StartAttemptResponse(ToAttemptResponse(attempt, exam, now), true);
    }

    private async Task<StartAttemptResponse> ResumeAfterConcurrentStartAsync(
        int examId, int studentId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await PostgresRowLock.LockExaminationAsync(db, examId, cancellationToken))
        {
            throw DomainException.NotFound("Examination was not found.");
        }

        var attemptId = await PostgresRowLock.LockAttemptForStudentAsync(db, examId, studentId, cancellationToken);
        if (!attemptId.HasValue) throw DomainException.Conflict("A simultaneous attempt could not be resumed.");
        var attempt = await LoadAttemptGraphAsync(attemptId.Value, cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (attempt.Status == AttemptStatus.Active && !ExamRules.IsBeforeDeadline(now, attempt.DeadlineAtUtc))
        {
            FinalizeLockedAttempt(attempt, SubmissionMode.Automatic, now);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            throw DomainException.Conflict("The existing examination attempt has reached its deadline.");
        }
        if (attempt.Status != AttemptStatus.Active)
        {
            throw DomainException.Conflict("A finalized examination attempt cannot be reopened.");
        }

        await transaction.CommitAsync(cancellationToken);
        return new StartAttemptResponse(ToAttemptResponse(attempt, attempt.Examination, now), false);
    }

    private async Task<bool> FinalizeIfStillOverdueAsync(int attemptId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await PostgresRowLock.LockAttemptAsync(db, attemptId, cancellationToken))
        {
            await transaction.CommitAsync(cancellationToken);
            return false;
        }

        var attempt = await LoadAttemptGraphAsync(attemptId, cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (attempt.Status != AttemptStatus.Active || now < attempt.DeadlineAtUtc)
        {
            await transaction.CommitAsync(cancellationToken);
            return false;
        }

        FinalizeLockedAttempt(attempt, SubmissionMode.Automatic, now);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation(
            "Automatically finalized overdue examination attempt {AttemptId} for exam {ExamId}.",
            attempt.Id, attempt.ExaminationId);
        return true;
    }

    private async Task<ExamAttempt?> LockAndLoadAttemptAsync(int attemptId, CancellationToken cancellationToken)
    {
        if (!await PostgresRowLock.LockAttemptAsync(db, attemptId, cancellationToken)) return null;
        return await LoadAttemptGraphAsync(attemptId, cancellationToken);
    }

    private async Task<ExamAttempt> LoadAttemptGraphAsync(int attemptId, CancellationToken cancellationToken)
    {
        return await db.ExamAttempts.AsSplitQuery()
            .Include(attempt => attempt.Examination)
                .ThenInclude(exam => exam.Subject)
            .Include(attempt => attempt.Examination)
                .ThenInclude(exam => exam.Questions.OrderBy(question => question.SortOrder))
                    .ThenInclude(question => question.Question)
                        .ThenInclude(question => question.Options)
            .Include(attempt => attempt.Answers)
                .ThenInclude(answer => answer.SelectedOption)
            .Include(attempt => attempt.Result)
            .SingleAsync(attempt => attempt.Id == attemptId, cancellationToken);
    }

    private void FinalizeLockedAttempt(ExamAttempt attempt, SubmissionMode mode, DateTime nowUtc)
    {
        if (attempt.Result is not null) return;
        if (attempt.Status != AttemptStatus.Active)
        {
            throw DomainException.Conflict("Only active examination attempts can be finalized.");
        }

        var orderedQuestions = attempt.Examination.Questions.OrderBy(item => item.SortOrder).ToList();
        var answersByQuestion = attempt.Answers.ToDictionary(answer => answer.QuestionId);
        var scoringQuestions = new List<ExamScoringQuestion>();
        foreach (var examQuestion in orderedQuestions)
        {
            var correctOption = examQuestion.Question.Options.SingleOrDefault(option => option.IsCorrect)
                ?? throw DomainException.Conflict("A question has no valid correct answer and cannot be scored.");
            answersByQuestion.TryGetValue(examQuestion.QuestionId, out var answer);
            scoringQuestions.Add(new ExamScoringQuestion(
                examQuestion.Question.Marks,
                correctOption.Id,
                answer?.SelectedOptionId));
        }

        var score = ExamEvaluationRules.Calculate(scoringQuestions, attempt.Examination.PassingMarks);
        var result = new ExamResult
        {
            ExamAttempt = attempt,
            TotalMarks = score.TotalMarks,
            ObtainedMarks = score.ObtainedMarks,
            Percentage = score.Percentage,
            CorrectAnswers = score.CorrectAnswers,
            IncorrectAnswers = score.IncorrectAnswers,
            UnansweredQuestions = score.UnansweredQuestions,
            IsPassed = score.IsPassed,
            IsPublished = false,
            CalculatedAtUtc = nowUtc
        };

        attempt.Status = mode == SubmissionMode.Manual ? AttemptStatus.Submitted : AttemptStatus.AutoFinalized;
        attempt.SubmissionMode = mode;
        attempt.SubmittedAtUtc = mode == SubmissionMode.Automatic && !ExamRules.IsBeforeDeadline(nowUtc, attempt.DeadlineAtUtc)
            ? attempt.DeadlineAtUtc
            : nowUtc;
        attempt.Result = result;
        db.ExamResults.Add(result);
    }

    private static void EnsureReadAccess(ExamAttempt attempt, UserRole role, int userId)
    {
        ResourceAccessRules.EnsureAttemptReadAccess(
            role, attempt.StudentId, attempt.Examination.Subject.OwnerUserId, userId);
    }

    private static StudentAttemptResponse ToAttemptResponse(ExamAttempt attempt, Examination exam, DateTime nowUtc)
    {
        var answers = attempt.Answers.ToDictionary(answer => answer.QuestionId);
        var questions = exam.Questions.OrderBy(item => item.SortOrder).Select(item =>
        {
            answers.TryGetValue(item.QuestionId, out var answer);
            return new StudentAttemptQuestionResponse(
                item.QuestionId,
                item.Question.Text,
                item.Question.Marks,
                item.SortOrder,
                item.Question.Options.OrderBy(option => option.SortOrder)
                    .Select(option => new StudentOptionResponse(option.Id, option.Text, option.SortOrder))
                    .ToList(),
                answer?.SelectedOptionId,
                answer?.UpdatedAtUtc);
        }).ToList();

        return new StudentAttemptResponse(
            attempt.Id,
            attempt.ExaminationId,
            attempt.StudentId,
            exam.Title,
            exam.Instructions,
            exam.Subject.Name,
            exam.TotalMarks,
            exam.PassingMarks,
            nowUtc,
            attempt.StartedAtUtc,
            attempt.DeadlineAtUtc,
            attempt.Status.ToString(),
            questions);
    }

    private static SubmissionReceipt ToSubmissionReceipt(ExamAttempt attempt) => new(
        attempt.Id,
        attempt.Status.ToString(),
        attempt.SubmissionMode?.ToString() ?? "Automatic",
        attempt.SubmittedAtUtc ?? attempt.DeadlineAtUtc,
        attempt.Result?.IsPublished ?? false);

    private static bool IsUniqueViolation(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException postgresException && postgresException.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return true;
            }
        }
        return false;
    }
}
