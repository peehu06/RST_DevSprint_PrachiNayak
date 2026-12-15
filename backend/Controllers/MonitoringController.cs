using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ExamSphere.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize(Roles = "Administrator,Examiner,Student")]
public sealed class MonitoringController(IMonitoringService monitoringService) : ApiControllerBase
{
    [HttpPost("attempts/{attemptId:int}/activity")]
    [Authorize(Roles = "Student")]
    [EnableRateLimiting("monitoring")]
    [ProducesResponseType<ActivityLogResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ActivityLogResponse>> Record(
        int attemptId, ActivityRequest request, CancellationToken cancellationToken)
    {
        var created = await monitoringService.RecordAsync(attemptId, CurrentUserId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("exams/{examId:int}/activity")]
    [Authorize(Roles = "Administrator,Examiner")]
    [ProducesResponseType<IReadOnlyList<ActivityLogResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ActivityLogResponse>>> GetForExam(
        int examId, [FromQuery] int? studentId, CancellationToken cancellationToken)
    {
        return Ok(await monitoringService.GetForExamAsync(
            examId, studentId, CurrentUserRole, CurrentUserId, cancellationToken));
    }
}
