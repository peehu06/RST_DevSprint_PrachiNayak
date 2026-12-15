using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Api.Controllers;

[ApiController]
[Route("api/questions")]
[Authorize(Roles = "Administrator,Examiner")]
public sealed class QuestionsController(IQuestionService questionService) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<QuestionStaffResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<QuestionStaffResponse>>> GetAll(
        [FromQuery] int? subjectId,
        [FromQuery] Difficulty? difficulty,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        return Ok(await questionService.GetAllAsync(subjectId, difficulty, search, CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<QuestionStaffResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<QuestionStaffResponse>> Create(QuestionRequest request, CancellationToken cancellationToken)
    {
        var created = await questionService.CreateAsync(request, CurrentUserRole, CurrentUserId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<QuestionStaffResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<QuestionStaffResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await questionService.GetByIdAsync(id, CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<QuestionStaffResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<QuestionStaffResponse>> Update(int id, QuestionRequest request, CancellationToken cancellationToken)
    {
        return Ok(await questionService.UpdateAsync(id, request, CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken)
    {
        await questionService.ArchiveAsync(id, CurrentUserRole, CurrentUserId, cancellationToken);
        return NoContent();
    }
}
