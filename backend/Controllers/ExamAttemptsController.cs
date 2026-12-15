using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize(Roles = "Administrator,Examiner,Student")]
public sealed class ExamAttemptsController(IExamAttemptService attemptService) : ApiControllerBase
{
    [HttpPost("exams/{examId:int}/attempts/start")]
    [Authorize(Roles = "Student")]
    [ProducesResponseType<StudentAttemptResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<StudentAttemptResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentAttemptResponse>> Start(int examId, CancellationToken cancellationToken)
    {
        var started = await attemptService.StartAsync(examId, CurrentUserId, cancellationToken);
        if (!started.Created) return Ok(started.Attempt);
        return CreatedAtRoute("GetAttemptById", new { attemptId = started.Attempt.AttemptId }, started.Attempt);
    }

    [HttpGet("attempts/{attemptId:int}", Name = "GetAttemptById")]
    [ProducesResponseType<StudentAttemptResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentAttemptResponse>> GetById(int attemptId, CancellationToken cancellationToken)
    {
        return Ok(await attemptService.GetByIdAsync(attemptId, CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpPut("attempts/{attemptId:int}/answers/{questionId:int}")]
    [Authorize(Roles = "Student")]
    [ProducesResponseType<SavedAnswerResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SavedAnswerResponse>> SaveAnswer(
        int attemptId, int questionId, AnswerRequest? request, CancellationToken cancellationToken)
    {
        return Ok(await attemptService.SaveAnswerAsync(attemptId, questionId, CurrentUserId, request, cancellationToken));
    }

    [HttpPost("attempts/{attemptId:int}/submit")]
    [Authorize(Roles = "Student")]
    [ProducesResponseType<SubmissionReceipt>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SubmissionReceipt>> Submit(int attemptId, CancellationToken cancellationToken)
    {
        return Ok(await attemptService.SubmitAsync(attemptId, CurrentUserId, cancellationToken));
    }
}
