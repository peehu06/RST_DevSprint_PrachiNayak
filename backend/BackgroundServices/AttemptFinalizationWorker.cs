using ExamSphere.Api.Interfaces;

namespace ExamSphere.Api.BackgroundServices;

public sealed class AttemptFinalizationWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<AttemptFinalizationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection")))
        {
            logger.LogInformation("Attempt finalization worker is idle because no database connection is configured.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var attemptService = scope.ServiceProvider.GetRequiredService<IExamAttemptService>();
                var finalized = await attemptService.FinalizeOverdueAttemptsAsync(stoppingToken);
                if (finalized > 0) logger.LogInformation("Automatically finalized {AttemptCount} overdue examination attempts.", finalized);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The overdue examination attempt scan failed.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), timeProvider, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
