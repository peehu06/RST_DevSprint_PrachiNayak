using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize(Roles = "Administrator,Examiner,Student")]
public sealed class ResultsController(IResultService resultService) : ApiControllerBase
{
    [HttpGet("results")]
    [ProducesResponseType<IReadOnlyList<ResultResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ResultResponse>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await resultService.GetAllAsync(CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpPost("results/{resultId:int}/publish")]
    [Authorize(Roles = "Administrator,Examiner")]
    [ProducesResponseType<ResultResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ResultResponse>> Publish(int resultId, CancellationToken cancellationToken)
    {
        return Ok(await resultService.PublishAsync(resultId, CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpGet("attempts/{attemptId:int}/result")]
    [ProducesResponseType<ResultResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ResultResponse>> GetForAttempt(int attemptId, CancellationToken cancellationToken)
    {
        return Ok(await resultService.GetForAttemptAsync(attemptId, CurrentUserRole, CurrentUserId, cancellationToken));
    }
}
