using System.Security.Cryptography;
using System.Text;
using ExamSphere.Api.Data;
using ExamSphere.Api.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ExamSphere.Api.IntegrationTests;

internal sealed class PostgresApiFactory : WebApplicationFactory<Program>
{
    public const string ExpectedDatabase = "examsphere_backend_hardening_test";
    public static readonly string TestPassword = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
    private readonly bool runFinalizationWorker;
    private readonly bool enableWebcamMonitoring;

    public PostgresApiFactory(bool runFinalizationWorker = false, bool enableWebcamMonitoring = false)
    {
        ConnectionString = Environment.GetEnvironmentVariable("EXAMSPHERE_TEST_CONNECTION")
            ?? throw new InvalidOperationException("Set EXAMSPHERE_TEST_CONNECTION to the isolated PostgreSQL test database.");
        AdminConnectionString = Environment.GetEnvironmentVariable("EXAMSPHERE_TEST_ADMIN_CONNECTION")
            ?? throw new InvalidOperationException("Set EXAMSPHERE_TEST_ADMIN_CONNECTION for lock-contention observation.");

        EnsureIsolatedConnection(ConnectionString);
        EnsureIsolatedConnection(AdminConnectionString);
        this.runFinalizationWorker = runFinalizationWorker;
        this.enableWebcamMonitoring = enableWebcamMonitoring;

        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", ConnectionString);
        Environment.SetEnvironmentVariable("Seed__Enabled", "false");
        Environment.SetEnvironmentVariable("Jwt__SigningKey", Convert.ToBase64String(Encoding.UTF8.GetBytes("integration-tests-only-signing-key-2026")));
    }

    public string ConnectionString { get; }
    public string AdminConnectionString { get; }

    public ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;
        return new ApplicationDbContext(options);
    }

    public async Task MigrateAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public async Task ResetAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.ExecuteSqlRawAsync("""
            TRUNCATE TABLE
                "ExamActivityLogs", "ExamResults", "StudentAnswers", "ExamAttempts",
                "ExamAssignments", "ExamQuestions", "Examinations", "QuestionOptions",
                "Questions", "Subjects", "Users"
            RESTART IDENTITY CASCADE
            """);
    }

    public async Task<TestScenario> SeedScenarioAsync()
    {
        await using var db = CreateDbContext();
        var hasher = new PasswordHasher<User>();

        User CreateUser(string name, string email, UserRole role)
        {
            var user = new User
            {
                FullName = name,
                Email = email,
                Role = role,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };
            user.PasswordHash = hasher.HashPassword(user, TestPassword);
            return user;
        }

        var admin = CreateUser("Test Administrator", "admin@hardening.test", UserRole.Administrator);
        var examinerOne = CreateUser("Test Examiner One", "examiner1@hardening.test", UserRole.Examiner);
        var examinerTwo = CreateUser("Test Examiner Two", "examiner2@hardening.test", UserRole.Examiner);
        var studentOne = CreateUser("Test Student One", "student1@hardening.test", UserRole.Student);
        var studentTwo = CreateUser("Test Student Two", "student2@hardening.test", UserRole.Student);
        db.Users.AddRange(admin, examinerOne, examinerTwo, studentOne, studentTwo);
        await db.SaveChangesAsync();

        var subjectOne = new Subject { Name = "Hardening Mathematics One", OwnerUserId = examinerOne.Id, Description = "Integration scenario" };
        var subjectTwo = new Subject { Name = "Hardening Mathematics Two", OwnerUserId = examinerTwo.Id, Description = "Authorization scenario" };
        db.Subjects.AddRange(subjectOne, subjectTwo);
        await db.SaveChangesAsync();

        var questionOne = CreateQuestion(subjectOne, examinerOne, "What is the test answer?", "TEST-CORRECT-OPTION", "Distractor A", "Distractor B", "Distractor C");
        var questionTwo = CreateQuestion(subjectTwo, examinerTwo, "Second examiner question?", "SECOND-CORRECT-OPTION", "Second A", "Second B", "Second C");
        db.Questions.AddRange(questionOne, questionTwo);
        await db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        var examOne = CreateExam("Hardening exam one", subjectOne, examinerOne, questionOne, now);
        examOne.Assignments.Add(new ExamAssignment { Student = studentOne, AssignedBy = examinerOne });
        examOne.Assignments.Add(new ExamAssignment { Student = studentTwo, AssignedBy = examinerOne });

        var examTwo = CreateExam("Hardening exam two", subjectTwo, examinerTwo, questionTwo, now);
        examTwo.Assignments.Add(new ExamAssignment { Student = studentOne, AssignedBy = examinerTwo });
        db.Examinations.AddRange(examOne, examTwo);
        await db.SaveChangesAsync();

        return new TestScenario(
            admin.Id,
            examinerOne.Id,
            examinerTwo.Id,
            studentOne.Id,
            studentTwo.Id,
            admin.Email,
            examinerOne.Email,
            examinerTwo.Email,
            studentOne.Email,
            studentTwo.Email,
            examOne.Id,
            examTwo.Id,
            questionOne.Id,
            questionOne.Options.Single(option => option.IsCorrect).Id,
            questionOne.Options.First(option => !option.IsCorrect).Id);
    }

    public async Task<int> CreateActiveAttemptAsync(
        int examId, int studentId, DateTime deadlineUtc, DateTime? startedAtUtc = null)
    {
        await using var db = CreateDbContext();
        var attempt = new ExamAttempt
        {
            ExaminationId = examId,
            StudentId = studentId,
            Status = AttemptStatus.Active,
            StartedAtUtc = startedAtUtc ?? DateTime.UtcNow,
            DeadlineAtUtc = deadlineUtc
        };
        db.ExamAttempts.Add(attempt);
        await db.SaveChangesAsync();
        return attempt.Id;
    }

    public async Task<int> CountForAttemptAsync(string table, int attemptId)
    {
        var sql = table switch
        {
            "StudentAnswers" => "SELECT COUNT(*)::int AS \"Value\" FROM \"StudentAnswers\" WHERE \"ExamAttemptId\" = {0}",
            "ExamResults" => "SELECT COUNT(*)::int AS \"Value\" FROM \"ExamResults\" WHERE \"ExamAttemptId\" = {0}",
            "ExamActivityLogs" => "SELECT COUNT(*)::int AS \"Value\" FROM \"ExamActivityLogs\" WHERE \"ExamAttemptId\" = {0}",
            _ => throw new ArgumentOutOfRangeException(nameof(table))
        };
        await using var db = CreateDbContext();
        return await db.Database.SqlQueryRaw<int>(sql, attemptId)
            .SingleAsync();
    }

    public async Task<int> CountAttemptForStudentAsync(int examId, int studentId)
    {
        await using var db = CreateDbContext();
        return await db.ExamAttempts.AsNoTracking()
            .CountAsync(attempt => attempt.ExaminationId == examId && attempt.StudentId == studentId);
    }

    public async Task<int> WaitForLockWaitersAsync(int minimum, TimeSpan timeout)
    {
        await using var connection = new NpgsqlConnection(AdminConnectionString);
        await connection.OpenAsync();
        var until = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < until)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT COUNT(*)::int
                FROM pg_stat_activity
                WHERE datname = @database
                  AND pid <> pg_backend_pid()
                  AND wait_event_type = 'Lock'
                """;
            command.Parameters.AddWithValue("database", ExpectedDatabase);
            var count = (int)(await command.ExecuteScalarAsync() ?? 0);
            if (count >= minimum) return count;
            await Task.Delay(25);
        }
        throw new TimeoutException($"Expected at least {minimum} PostgreSQL lock waiter(s) within {timeout}.");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        if (enableWebcamMonitoring)
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["WebcamMonitoring:Enabled"] = "true" }));
        }
        builder.ConfigureLogging(logging => logging.ClearProviders());
        if (!runFinalizationWorker)
        {
            builder.ConfigureServices(services => services.RemoveAll<IHostedService>());
        }
    }

    private static Question CreateQuestion(Subject subject, User createdBy, string text, string correct, params string[] distractors)
    {
        var question = new Question
        {
            Subject = subject,
            CreatedBy = createdBy,
            Text = text,
            Marks = 1,
            Difficulty = Difficulty.Easy
        };
        question.Options.Add(new QuestionOption { Text = correct, SortOrder = 1, IsCorrect = true });
        for (var index = 0; index < distractors.Length; index++)
        {
            question.Options.Add(new QuestionOption { Text = distractors[index], SortOrder = index + 2, IsCorrect = false });
        }
        return question;
    }

    private static Examination CreateExam(string title, Subject subject, User examiner, Question question, DateTime now)
    {
        var exam = new Examination
        {
            Title = title,
            Description = "PostgreSQL integration test",
            Instructions = "Choose one option.",
            Subject = subject,
            CreatedBy = examiner,
            TotalMarks = question.Marks,
            PassingMarks = 1,
            StartsAtUtc = now.AddMinutes(-5),
            EndsAtUtc = now.AddHours(2),
            DurationMinutes = 60,
            IsPublished = true,
            PublishedAtUtc = now
        };
        exam.Questions.Add(new ExamQuestion { Question = question, SortOrder = 1 });
        return exam;
    }

    private static void EnsureIsolatedConnection(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (!string.Equals(builder.Database, ExpectedDatabase, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Integration tests require database '{ExpectedDatabase}', not '{builder.Database}'.");
        }
    }
}

internal sealed record TestScenario(
    int AdminId,
    int ExaminerOneId,
    int ExaminerTwoId,
    int StudentOneId,
    int StudentTwoId,
    string AdminEmail,
    string ExaminerOneEmail,
    string ExaminerTwoEmail,
    string StudentOneEmail,
    string StudentTwoEmail,
    int ExamOneId,
    int ExamTwoId,
    int QuestionOneId,
    int CorrectOptionId,
    int IncorrectOptionId);
