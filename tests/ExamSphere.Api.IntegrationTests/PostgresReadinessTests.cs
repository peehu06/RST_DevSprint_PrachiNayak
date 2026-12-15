using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace ExamSphere.Api.IntegrationTests;

[Collection("PostgreSQL integration")]
public sealed class PostgresReadinessTests
{
    [Fact]
    public async Task ReadinessExecutesPostgresQueryAndReturnsReady()
    {
        await using var fixture = await PostgresApiTestFixture.CreateAsync();

        using var response = await fixture.Client.GetAsync("/api/health/ready");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("ready", payload.RootElement.GetProperty("status").GetString());
        Assert.Equal("ready", payload.RootElement.GetProperty("database").GetString());

        using var liveness = await fixture.Client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, liveness.StatusCode);
        using var livenessPayload = JsonDocument.Parse(await liveness.Content.ReadAsStringAsync());
        Assert.Equal("ok", livenessPayload.RootElement.GetProperty("status").GetString());
        Assert.True(livenessPayload.RootElement.GetProperty("databaseConfigured").GetBoolean());
    }

    [Fact]
    public async Task ReadinessReturnsServiceUnavailableWhenPostgresCannotBeReached()
    {
        var originalConnection = Environment.GetEnvironmentVariable("EXAMSPHERE_TEST_CONNECTION")
            ?? throw new InvalidOperationException("EXAMSPHERE_TEST_CONNECTION is required.");
        var unavailableConnection = new NpgsqlConnectionStringBuilder(originalConnection)
        {
            Port = 1,
            Timeout = 1,
            Pooling = false
        }.ConnectionString;

        Environment.SetEnvironmentVariable("EXAMSPHERE_TEST_CONNECTION", unavailableConnection);
        try
        {
            using var factory = new PostgresApiFactory();
            using var client = factory.CreateClient();
            using var response = await client.GetAsync("/api/health/ready");

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.NotNull(problem);
            Assert.Equal(503, problem.Status);
            Assert.Equal("Service not ready", problem.Title);
        }
        finally
        {
            Environment.SetEnvironmentVariable("EXAMSPHERE_TEST_CONNECTION", originalConnection);
        }
    }
}
