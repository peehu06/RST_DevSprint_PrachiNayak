using System.Buffers;
using ExamSphere.Api.Data;
using ExamSphere.Api.Models;
using ExamSphere.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize(Roles = "Student")]
public sealed class WebcamMonitoringController(
    IConfiguration configuration,
    ApplicationDbContext db,
    TimeProvider timeProvider,
    YuNetFaceDetector detector,
    MonitoringService monitoring) : ApiControllerBase
{
    [HttpGet("webcam-monitoring")]
    public IActionResult GetAvailability() => Ok(new { enabled = IsEnabled });

    [HttpPost("attempts/{attemptId:int}/webcam/frame")]
    [EnableRateLimiting("webcam")]
    [RequestSizeLimit(YuNetFaceDetector.MaxFrameBytes)]
    [Consumes("image/jpeg")]
    public async Task<IActionResult> CheckFrame(int attemptId, CancellationToken cancellationToken)
    {
        EnsureEnabled();
        await EnsureActiveOwnerAsync(attemptId, cancellationToken);
        if (Request.ContentLength > YuNetFaceDetector.MaxFrameBytes)
            return StatusCode(StatusCodes.Status413PayloadTooLarge);

        var frame = ArrayPool<byte>.Shared.Rent(YuNetFaceDetector.MaxFrameBytes + 1);
        int count;
        try
        {
            var length = await Request.Body.ReadAtLeastAsync(
                frame.AsMemory(0, YuNetFaceDetector.MaxFrameBytes + 1),
                YuNetFaceDetector.MaxFrameBytes + 1, false, cancellationToken);
            if (length > YuNetFaceDetector.MaxFrameBytes)
                return StatusCode(StatusCodes.Status413PayloadTooLarge);

            cancellationToken.ThrowIfCancellationRequested();
            count = detector.CountFaces(frame, length);
        }
        catch (BadHttpRequestException error) when (error.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(frame, clearArray: true);
        }

        var state = count switch
        {
            0 => BrowserActivityType.WebcamNoFace,
            1 => BrowserActivityType.WebcamFacePresent,
            _ => BrowserActivityType.WebcamMultipleFaces
        };

        await monitoring.RecordWebcamAsync(attemptId, CurrentUserId, state, cancellationToken);
        return Ok(new { state = state.ToString(), faceCount = count });
    }

    [HttpPost("attempts/{attemptId:int}/webcam/disconnected")]
    [EnableRateLimiting("webcam")]
    public async Task<IActionResult> ReportDisconnection(int attemptId, CancellationToken cancellationToken)
    {
        EnsureEnabled();
        await monitoring.RecordWebcamAsync(
            attemptId, CurrentUserId, BrowserActivityType.WebcamDisconnected, cancellationToken);
        return NoContent();
    }

    private bool IsEnabled => configuration.GetValue<bool>("WebcamMonitoring:Enabled");

    private void EnsureEnabled()
    {
        if (!IsEnabled) throw DomainException.NotFound("Webcam monitoring is disabled.");
    }

    private async Task EnsureActiveOwnerAsync(int attemptId, CancellationToken cancellationToken)
    {
        var attempt = await db.ExamAttempts.AsNoTracking()
            .Where(item => item.Id == attemptId && item.StudentId == CurrentUserId)
            .Select(item => new { item.Status, item.DeadlineAtUtc })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw DomainException.NotFound("Examination attempt was not found.");
        if (attempt.Status != AttemptStatus.Active ||
            !ExamRules.IsBeforeDeadline(timeProvider.GetUtcNow().UtcDateTime, attempt.DeadlineAtUtc))
            throw DomainException.Conflict("Webcam events are accepted only during an active attempt.");
    }
}
