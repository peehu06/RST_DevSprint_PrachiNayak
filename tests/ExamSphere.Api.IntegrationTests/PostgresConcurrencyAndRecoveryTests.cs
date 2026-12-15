using System.Net;
using System.Net.Http.Json;
using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ExamSphere.Api.IntegrationTests;

[Collection("PostgreSQL integration")]
public sealed class PostgresConcurrencyAndRecoveryTests
{
    [Fact]
    public async Task ConcurrentStartsCreateOneAttemptAndReturnThatAttemptToEveryRequest()
    {
        await using var fixture = await PostgresApiTestFixture.CreateAsync();
        using var student = await fixture.LoginAsync(fixture.Scenario.StudentOneEmail);

        var responses = await Task.WhenAll(Enumerable.Range(0, 12).Select(async _ =>
        {
            using var response = await student.PostAsync($"/api/exams/{fixture.Scenario.ExamOneId}/attempts/start", null);
            var body = await response.Content.ReadFromJsonAsync<StudentAttemptResponse>();
            return (response.StatusCode, AttemptId: body?.AttemptId);
        }));

        Assert.All(responses, response => Assert.Contains(response.StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Created }));
        Assert.All(responses, response => Assert.NotNull(response.AttemptId));
        Assert.Single(responses.Select(response => response.AttemptId).Distinct());
        Assert.Equal(1, await fixture.Factory.CountAttemptForStudentAsync(
            fixture.Scenario.ExamOneId, fixture.Scenario.StudentOneId));
    }

    [Fact]
    public async Task ConcurrentAnswerSavesSerializeAndKeepOneAnswerRow()
    {
        await using var fixture = await PostgresApiTestFixture.CreateAsync();
        using var student = await fixture.LoginAsync(fixture.Scenario.StudentOneEmail);
        var attemptId = await fixture.StartAttemptAsync(student);

        var selectedOptions = new[] { fixture.Scenario.CorrectOptionId, fixture.Scenario.IncorrectOptionId };
        var responses = await Task.WhenAll(selectedOptions.Select(async optionId =>
        {
            using var response = await student.PutAsJsonAsync(
                $"/api/attempts/{attemptId}/answers/{fixture.Scenario.QuestionOneId}",
                new AnswerRequest { SelectedOptionId = optionId });
            return response.StatusCode;
        }));

        Assert.All(responses, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.Equal(1, await fixture.Factory.CountForAttemptAsync("StudentAnswers", attemptId));
        await using var db = fixture.Factory.CreateDbContext();
        var answer = await db.StudentAnswers.AsNoTracking().SingleAsync(item => item.ExamAttemptId == attemptId);
        Assert.Contains(answer.SelectedOptionId!.Value, selectedOptions);
    }

    [Fact]
    public async Task ConcurrentManualSubmissionsCreateOneResult()
    {
        await using var fixture = await PostgresApiTestFixture.CreateAsync();
        using var student = await fixture.LoginAsync(fixture.Scenario.StudentOneEmail);
        var attemptId = await fixture.StartAttemptAsync(student);

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
        {
            using var response = await student.PostAsync($"/api/attempts/{attemptId}/submit", null);
            var receipt = await response.Content.ReadFromJsonAsync<SubmissionReceipt>();
            return (response.StatusCode, Receipt: receipt);
        }));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.All(responses, response => Assert.NotNull(response.Receipt));
        Assert.All(responses, response => Assert.Equal("Submitted", response.Receipt!.Status));
        Assert.Equal(1, await fixture.Factory.CountForAttemptAsync("ExamResults", attemptId));
    }

    [Fact]
    public async Task ManualSubmissionRacingOverdueFinalizerPersistsOneResult()
    {
        await using var fixture = await PostgresApiTestFixture.CreateAsync();
        using var student = await fixture.LoginAsync(fixture.Scenario.StudentOneEmail);
        var attemptId = await fixture.Factory.CreateActiveAttemptAsync(
            fixture.Scenario.ExamOneId,
            fixture.Scenario.StudentOneId,
            DateTime.UtcNow.AddSeconds(-5));

        await using var lockConnection = new NpgsqlConnection(fixture.Factory.AdminConnectionString);
        await lockConnection.OpenAsync();
        await using var lockTransaction = await lockConnection.BeginTransactionAsync();
        await LockAttemptAsync(lockConnection, lockTransaction, attemptId);

        var manualSubmit = student.PostAsync($"/api/attempts/{attemptId}/submit", null);
        var automaticFinalize = Task.Run(async () =>
        {
            using var scope = fixture.Factory.Services.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IExamAttemptService>();
            return await service.FinalizeOverdueAttemptsAsync(CancellationToken.None);
        });

        await fixture.Factory.WaitForLockWaitersAsync(2, TimeSpan.FromSeconds(10));
        await lockTransaction.CommitAsync();

        using var submitResponse = await manualSubmit;
        var receipt = await submitResponse.Content.ReadFromJsonAsync<SubmissionReceipt>();
        var finalizedByWorker = await automaticFinalize;
        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);
        Assert.NotNull(receipt);
        Assert.InRange(finalizedByWorker, 0, 1);
        Assert.Equal(1, await fixture.Factory.CountForAttemptAsync("ExamResults", attemptId));

        await using var db = fixture.Factory.CreateDbContext();
        var attempt = await db.ExamAttempts.AsNoTracking().Include(item => item.Result).SingleAsync(item => item.Id == attemptId);
        Assert.Contains(attempt.Status, new[] { AttemptStatus.Submitted, AttemptStatus.AutoFinalized });
        Assert.NotNull(attempt.Result);
        Assert.Equal(attempt.Status == AttemptStatus.Submitted ? SubmissionMode.Manual : SubmissionMode.Automatic, attempt.SubmissionMode);
    }

    [Fact]
    public async Task AnswerWaitingOnPostgresRowLockIsRejectedAfterItsDeadline()
    {
        await using var fixture = await PostgresApiTestFixture.CreateAsync();
        using var student = await fixture.LoginAsync(fixture.Scenario.StudentOneEmail);
        var deadline = DateTime.UtcNow.AddMilliseconds(1400);
        var attemptId = await fixture.Factory.CreateActiveAttemptAsync(
            fixture.Scenario.ExamOneId, fixture.Scenario.StudentOneId, deadline);

        await using var lockConnection = new NpgsqlConnection(fixture.Factory.AdminConnectionString);
        await lockConnection.OpenAsync();
        await using var lockTransaction = await lockConnection.BeginTransactionAsync();
        await LockAttemptAsync(lockConnection, lockTransaction, attemptId);

        var saveAnswer = student.PutAsJsonAsync(
            $"/api/attempts/{attemptId}/answers/{fixture.Scenario.QuestionOneId}",
            new AnswerRequest { SelectedOptionId = fixture.Scenario.CorrectOptionId });
        await fixture.Factory.WaitForLockWaitersAsync(1, TimeSpan.FromSeconds(10));
        var wait = deadline.AddMilliseconds(150) - DateTime.UtcNow;
        if (wait > TimeSpan.Zero) await Task.Delay(wait);
        await lockTransaction.CommitAsync();

        using var response = await saveAnswer;
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(0, await fixture.Factory.CountForAttemptAsync("StudentAnswers", attemptId));
        Assert.Equal(1, await fixture.Factory.CountForAttemptAsync("ExamResults", attemptId));

        await using var db = fixture.Factory.CreateDbContext();
        var attempt = await db.ExamAttempts.AsNoTracking().SingleAsync(item => item.Id == attemptId);
        Assert.Equal(AttemptStatus.AutoFinalized, attempt.Status);
    }

    [Fact]
    public async Task OverdueAttemptIsRecoveredWhenApiRestarts()
    {
        await using var fixture = await PostgresApiTestFixture.CreateAsync();
        var connectionString = fixture.Factory.ConnectionString;
        var attemptId = await fixture.Factory.CreateActiveAttemptAsync(
            fixture.Scenario.ExamOneId,
            fixture.Scenario.StudentOneId,
            DateTime.UtcNow.AddSeconds(2));

        fixture.StopApi();
        await Task.Delay(TimeSpan.FromMilliseconds(2300));
        await using (var offlineConnection = new NpgsqlConnection(connectionString))
        {
            await offlineConnection.OpenAsync();
            await using var statusCommand = offlineConnection.CreateCommand();
            statusCommand.CommandText = "SELECT \"Status\" FROM \"ExamAttempts\" WHERE \"Id\" = @id";
            statusCommand.Parameters.AddWithValue("id", attemptId);
            Assert.Equal("Active", await statusCommand.ExecuteScalarAsync());
        }

        fixture.StartApi(runFinalizationWorker: true);
        var recovered = await WaitForRecoveryAsync(connectionString, attemptId, TimeSpan.FromSeconds(10));
        Assert.Equal("AutoFinalized", recovered.Status);
        Assert.Equal(1, recovered.ResultCount);
    }

    private static async Task LockAttemptAsync(
        NpgsqlConnection connection, NpgsqlTransaction transaction, int attemptId)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT \"Id\" FROM \"ExamAttempts\" WHERE \"Id\" = @id FOR UPDATE";
        command.Parameters.AddWithValue("id", attemptId);
        Assert.NotNull(await command.ExecuteScalarAsync());
    }

    private static async Task<(string Status, int ResultCount)> WaitForRecoveryAsync(
        string connectionString, int attemptId, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT attempt."Status", COUNT(result."Id")::int
                FROM "ExamAttempts" attempt
                LEFT JOIN "ExamResults" result ON result."ExamAttemptId" = attempt."Id"
                WHERE attempt."Id" = @id
                GROUP BY attempt."Status"
                """;
            command.Parameters.AddWithValue("id", attemptId);
            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var status = reader.GetString(0);
                var resultCount = reader.GetInt32(1);
                if (status == "AutoFinalized" && resultCount == 1) return (status, resultCount);
            }
            await Task.Delay(50);
        }
        throw new TimeoutException("The new API worker did not recover the overdue attempt after restart.");
    }
}
