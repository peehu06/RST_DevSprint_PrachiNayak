using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ExamSphere.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.IntegrationTests;

[Collection("PostgreSQL integration")]
public sealed class PostgresSecurityAndMonitoringTests
{
    [Fact]
    public async Task StudentsAndExaminersCannotReadAnotherOwnersAttemptOrActivity()
    {
        await using var fixture = await PostgresApiTestFixture.CreateAsync();
        using var studentOne = await fixture.LoginAsync(fixture.Scenario.StudentOneEmail);
        using var studentTwo = await fixture.LoginAsync(fixture.Scenario.StudentTwoEmail);
        using var examinerTwo = await fixture.LoginAsync(fixture.Scenario.ExaminerTwoEmail);
        var attemptId = await fixture.StartAttemptAsync(studentOne);

        using var crossStudent = await studentTwo.GetAsync($"/api/attempts/{attemptId}");
        using var crossExaminerAttempt = await examinerTwo.GetAsync($"/api/attempts/{attemptId}");
        using var crossExaminerActivity = await examinerTwo.GetAsync($"/api/exams/{fixture.Scenario.ExamOneId}/activity");

        Assert.Equal(HttpStatusCode.NotFound, crossStudent.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, crossExaminerAttempt.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, crossExaminerActivity.StatusCode);
    }

    [Fact]
    public async Task StudentAttemptDoesNotExposeCorrectAnswerMetadata()
    {
        await using var fixture = await PostgresApiTestFixture.CreateAsync();
        using var student = await fixture.LoginAsync(fixture.Scenario.StudentOneEmail);
        var attemptId = await fixture.StartAttemptAsync(student);

        using var response = await student.GetAsync($"/api/attempts/{attemptId}");
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var json = document.RootElement.GetRawText();

        Assert.DoesNotContain("isCorrect", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("correctOptionId", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("correctAnswer", json, StringComparison.OrdinalIgnoreCase);
        Assert.All(document.RootElement.GetProperty("questions")[0].GetProperty("options").EnumerateArray(), option =>
        {
            var names = option.EnumerateObject().Select(property => property.Name).ToArray();
            Assert.Equal(new[] { "id", "text", "sortOrder" }, names);
        });
    }

    [Fact]
    public async Task ExistingJwtIsRejectedAfterAccountDeactivation()
    {
        await using var fixture = await PostgresApiTestFixture.CreateAsync();
        using var admin = await fixture.LoginAsync(fixture.Scenario.AdminEmail);
        using var student = await fixture.LoginAsync(fixture.Scenario.StudentTwoEmail);

        using var deactivate = await admin.PostAsync($"/api/users/{fixture.Scenario.StudentTwoId}/deactivate", null);
        Assert.Equal(HttpStatusCode.NoContent, deactivate.StatusCode);
        using var protectedResponse = await student.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, protectedResponse.StatusCode);
    }

    [Fact]
    public async Task MonitoringEventPostedByStudentIsPersistedInPostgres()
    {
        await using var fixture = await PostgresApiTestFixture.CreateAsync();
        using var student = await fixture.LoginAsync(fixture.Scenario.StudentOneEmail);
        var attemptId = await fixture.StartAttemptAsync(student);

        using var response = await student.PostAsJsonAsync($"/api/attempts/{attemptId}/activity", new
        {
            eventType = "TabHidden",
            warningShown = true
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var eventResponse = await response.Content.ReadFromJsonAsync<JsonDocument>();
        Assert.NotNull(eventResponse);
        var eventId = eventResponse.RootElement.GetProperty("id").GetInt32();

        await using var db = fixture.Factory.CreateDbContext();
        var persisted = await db.ExamActivityLogs.AsNoTracking().SingleAsync(item => item.Id == eventId);
        Assert.Equal(attemptId, persisted.ExamAttemptId);
        Assert.Equal(BrowserActivityType.TabHidden, persisted.EventType);
        Assert.True(persisted.WarningShown);
        Assert.InRange(Math.Abs((DateTime.UtcNow - persisted.ReceivedAtUtc).TotalSeconds), 0, 10);
    }
}
