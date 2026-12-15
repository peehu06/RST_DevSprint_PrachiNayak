using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using ExamSphere.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;

namespace ExamSphere.Api.Data;

public sealed class DemoDataSeeder(
    ApplicationDbContext db,
    IPasswordHasher<User> passwordHasher,
    IExamService examService,
    TimeProvider timeProvider,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<DemoDataSeeder> logger)
{
    private const string DemoSubjectName = "ExamSphere Demo Mathematics";

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException("Demo data seeding is available only in the Development environment.");
        }

        var demoPassword = configuration["Seed:DemoPassword"];
        if (string.IsNullOrWhiteSpace(demoPassword) || demoPassword.Length < 12 || demoPassword.StartsWith("replace-", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Set Seed:DemoPassword locally to a strong password of at least 12 characters.");
        }

        var adminEmail = ReadEmail("Seed:AdministratorEmail");
        var examinerEmail = ReadEmail("Seed:ExaminerEmail");
        var studentEmail = ReadEmail("Seed:StudentEmail");
        if (new[] { adminEmail, examinerEmail, studentEmail }.Distinct(StringComparer.OrdinalIgnoreCase).Count() != 3)
        {
            throw new InvalidOperationException("Demo Administrator, Examiner and Student emails must be different.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var administrator = await GetOrCreateUserAsync(
            "Demo Administrator", adminEmail, UserRole.Administrator, demoPassword, now, cancellationToken);
        var examiner = await GetOrCreateUserAsync(
            "Demo Examiner", examinerEmail, UserRole.Examiner, demoPassword, now, cancellationToken);
        var student = await GetOrCreateUserAsync(
            "Demo Student", studentEmail, UserRole.Student, demoPassword, now, cancellationToken);

        var subject = await db.Subjects.SingleOrDefaultAsync(
            item => item.OwnerUserId == examiner.Id && item.Name == DemoSubjectName,
            cancellationToken);
        if (subject is null)
        {
            subject = new Subject
            {
                Name = DemoSubjectName,
                Description = "Ten practice questions for the local ExamSphere demo.",
                OwnerUserId = examiner.Id,
                IsActive = true,
                CreatedAtUtc = now
            };
            db.Subjects.Add(subject);
            await db.SaveChangesAsync(cancellationToken);
        }
        else if (!subject.IsActive)
        {
            throw new InvalidOperationException("The existing demo subject is inactive; seeding will not reactivate user data.");
        }

        var questions = new List<Question>(DemoSeedData.Questions.Count);
        foreach (var seed in DemoSeedData.Questions)
        {
            var question = await db.Questions.Include(item => item.Options)
                .SingleOrDefaultAsync(item => item.SubjectId == subject.Id && item.Text == seed.Text, cancellationToken);
            if (question is null)
            {
                question = new Question
                {
                    SubjectId = subject.Id,
                    CreatedByUserId = examiner.Id,
                    Text = seed.Text,
                    Marks = 1m,
                    Difficulty = seed.Difficulty,
                    CreatedAtUtc = now,
                    Options = seed.Options.Select((option, index) => new QuestionOption
                    {
                        Text = option.Text,
                        IsCorrect = option.IsCorrect,
                        SortOrder = index
                    }).ToList()
                };
                db.Questions.Add(question);
            }
            else if (question.IsArchived || question.Options.Count != 4 || question.Options.Count(option => option.IsCorrect) != 1 ||
                     question.Options.Select(option => option.Text.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 4)
            {
                throw new InvalidOperationException("An existing demo question is archived or invalid; seeding will not rewrite it.");
            }

            questions.Add(question);
        }

        await db.SaveChangesAsync(cancellationToken);

        var dayStartUtc = DateTime.SpecifyKind(now.Date, DateTimeKind.Utc);
        var examTitle = $"ExamSphere Demo Examination {dayStartUtc:yyyy-MM-dd}";
        var exam = await db.Examinations.Include(item => item.Assignments)
            .SingleOrDefaultAsync(item => item.SubjectId == subject.Id && item.Title == examTitle, cancellationToken);
        if (exam is null)
        {
            exam = new Examination
            {
                Title = examTitle,
                Description = "A seeded, local-only examination for demonstrating the ExamSphere workflow.",
                Instructions = "Select one answer per question. The attempt timer is controlled by the server.",
                SubjectId = subject.Id,
                CreatedByUserId = examiner.Id,
                TotalMarks = questions.Sum(question => question.Marks),
                PassingMarks = 6m,
                StartsAtUtc = dayStartUtc,
                EndsAtUtc = dayStartUtc.AddDays(1),
                DurationMinutes = 30,
                CreatedAtUtc = now,
                Questions = questions.Select((question, index) => new ExamQuestion
                {
                    Question = question,
                    SortOrder = index + 1
                }).ToList()
            };
            db.Examinations.Add(exam);
            await db.SaveChangesAsync(cancellationToken);

            db.ExamAssignments.Add(new ExamAssignment
            {
                ExaminationId = exam.Id,
                StudentId = student.Id,
                AssignedByUserId = examiner.Id,
                IsActive = true,
                AssignedAtUtc = now
            });
            await db.SaveChangesAsync(cancellationToken);
        }
        else if (!exam.Assignments.Any(assignment => assignment.StudentId == student.Id && assignment.IsActive))
        {
            throw new InvalidOperationException("The existing demo exam is missing its Student assignment; seeding will not bypass publication locks.");
        }

        var examId = exam.Id;
        var shouldPublish = !exam.IsPublished;
        await transaction.CommitAsync(cancellationToken);

        if (shouldPublish)
        {
            await examService.PublishAsync(examId, UserRole.Examiner, examiner.Id, cancellationToken);
        }

        logger.LogInformation("Development demo data is ready: 3 role accounts, 1 subject, 10 questions and 1 exam.");
    }

    private async Task<User> GetOrCreateUserAsync(
        string fullName,
        string email,
        UserRole role,
        string demoPassword,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(item => item.Email == email, cancellationToken);
        if (user is not null)
        {
            if (user.Role != role || !user.IsActive)
            {
                throw new InvalidOperationException("A configured demo email already belongs to an inactive or differently assigned role.");
            }

            return user;
        }

        user = new User
        {
            FullName = fullName,
            Email = email,
            Role = role,
            IsActive = true,
            CreatedAtUtc = nowUtc
        };
        user.PasswordHash = passwordHasher.HashPassword(user, demoPassword);
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        return user;
    }

    private string ReadEmail(string key)
    {
        var value = configuration[key]?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(value) || !MailAddress.TryCreate(value, out var address) || address.Address != value)
        {
            throw new InvalidOperationException($"Set a valid local value for {key} before enabling demo seeding.");
        }

        return value;
    }
}
