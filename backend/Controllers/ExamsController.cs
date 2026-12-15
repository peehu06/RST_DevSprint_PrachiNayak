using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Api.Controllers;

[ApiController]
[Route("api/exams")]
[Authorize(Roles = "Administrator,Examiner")]
public sealed class ExamsController(IExamService examService) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ExamStaffResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ExamStaffResponse>>> GetAll(
        [FromQuery] bool? isPublished,
        CancellationToken cancellationToken)
    {
        return Ok(await examService.GetAllAsync(isPublished, CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<ExamStaffResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ExamStaffResponse>> Create(ExamRequest request, CancellationToken cancellationToken)
    {
        var created = await examService.CreateAsync(request, CurrentUserRole, CurrentUserId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { examId = created.Id }, created);
    }

    [HttpGet("{examId:int}")]
    [ProducesResponseType<ExamStaffResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ExamStaffResponse>> GetById(int examId, CancellationToken cancellationToken)
    {
        return Ok(await examService.GetByIdAsync(examId, CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpPut("{examId:int}")]
    [ProducesResponseType<ExamStaffResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ExamStaffResponse>> Update(int examId, ExamRequest request, CancellationToken cancellationToken)
    {
        return Ok(await examService.UpdateAsync(examId, request, CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpPost("{examId:int}/publish")]
    [ProducesResponseType<ExamStaffResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ExamStaffResponse>> Publish(int examId, CancellationToken cancellationToken)
    {
        return Ok(await examService.PublishAsync(examId, CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpPost("{examId:int}/unpublish")]
    [ProducesResponseType<ExamStaffResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ExamStaffResponse>> Unpublish(int examId, CancellationToken cancellationToken)
    {
        return Ok(await examService.UnpublishAsync(examId, CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpPut("{examId:int}/assignments")]
    [ProducesResponseType<IReadOnlyList<AssignmentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AssignmentResponse>>> SetAssignments(
        int examId,
        AssignmentRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await examService.SetAssignmentsAsync(examId, request, CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpGet("{examId:int}/assignments")]
    [ProducesResponseType<IReadOnlyList<AssignmentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AssignmentResponse>>> GetAssignments(int examId, CancellationToken cancellationToken)
    {
        return Ok(await examService.GetAssignmentsAsync(examId, CurrentUserRole, CurrentUserId, cancellationToken));
    }
}
