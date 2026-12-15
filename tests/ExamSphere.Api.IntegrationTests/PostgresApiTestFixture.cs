using System.Net.Http.Headers;
using System.Net.Http.Json;
using ExamSphere.Api.DTOs;

namespace ExamSphere.Api.IntegrationTests;

internal sealed class PostgresApiTestFixture : IAsyncDisposable
{
    private PostgresApiFactory? factory;

    private PostgresApiTestFixture(PostgresApiFactory factory, TestScenario scenario)
    {
        this.factory = factory;
        Scenario = scenario;
        Client = factory.CreateClient();
    }

    public HttpClient Client { get; private set; }
    public TestScenario Scenario { get; }
    public PostgresApiFactory Factory => factory ?? throw new ObjectDisposedException(nameof(PostgresApiTestFixture));

    public static async Task<PostgresApiTestFixture> CreateAsync(
        bool runFinalizationWorker = false, bool enableWebcamMonitoring = false)
    {
        var factory = new PostgresApiFactory(runFinalizationWorker, enableWebcamMonitoring);
        try
        {
            await factory.MigrateAsync();
            await factory.ResetAsync();
            var scenario = await factory.SeedScenarioAsync();
            return new PostgresApiTestFixture(factory, scenario);
        }
        catch
        {
            factory.Dispose();
            throw;
        }
    }

    public async Task<HttpClient> LoginAsync(string email)
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = PostgresApiFactory.TestPassword
        });
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>()
            ?? throw new InvalidOperationException("The API returned an empty login response.");
        var authorized = Factory.CreateClient();
        authorized.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return authorized;
    }

    public async Task<int> StartAttemptAsync(HttpClient studentClient, int? examId = null)
    {
        var response = await studentClient.PostAsync($"/api/exams/{examId ?? Scenario.ExamOneId}/attempts/start", null);
        response.EnsureSuccessStatusCode();
        var attempt = await response.Content.ReadFromJsonAsync<StudentAttemptResponse>()
            ?? throw new InvalidOperationException("The API returned an empty attempt response.");
        return attempt.AttemptId;
    }

    public void StopApi()
    {
        Client.Dispose();
        factory?.Dispose();
        factory = null;
    }

    public void StartApi(bool runFinalizationWorker)
    {
        if (factory is not null) throw new InvalidOperationException("Stop the current API host before restarting it.");
        factory = new PostgresApiFactory(runFinalizationWorker);
        Client = factory.CreateClient();
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        factory?.Dispose();
        factory = null;
        await ValueTask.CompletedTask;
    }
}
