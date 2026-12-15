using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Api.Controllers;

[ApiController]
[Route("api/subjects")]
[Authorize(Roles = "Administrator,Examiner")]
public sealed class SubjectsController(ISubjectService subjectService) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SubjectResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SubjectResponse>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await subjectService.GetAllAsync(CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<SubjectResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SubjectResponse>> Create(SubjectRequest request, CancellationToken cancellationToken)
    {
        var created = await subjectService.CreateAsync(request, CurrentUserRole, CurrentUserId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<SubjectResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SubjectResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await subjectService.GetByIdAsync(id, CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<SubjectResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SubjectResponse>> Update(int id, SubjectRequest request, CancellationToken cancellationToken)
    {
        return Ok(await subjectService.UpdateAsync(id, request, CurrentUserRole, CurrentUserId, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        await subjectService.DeactivateAsync(id, CurrentUserRole, CurrentUserId, cancellationToken);
        return NoContent();
    }
}
