using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = nameof(UserRole.Administrator))]
public sealed class UsersController(IUserService userService) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<UserSummary>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserSummary>>> GetAll(
        [FromQuery] UserRole? role, [FromQuery] string? search, CancellationToken cancellationToken)
    {
        return Ok(await userService.GetAllAsync(role, search, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<UserSummary>(StatusCodes.Status201Created)]
    public async Task<ActionResult<UserSummary>> Create(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var created = await userService.CreateAsync(request, cancellationToken);
        return CreatedAtRoute("GetUserById", new { id = created.Id }, created);
    }

    [HttpGet("{id:int}", Name = "GetUserById")]
    [ProducesResponseType<UserSummary>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserSummary>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await userService.GetByIdAsync(id, cancellationToken));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<UserSummary>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserSummary>> Update(int id, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        return Ok(await userService.UpdateAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:int}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        await userService.SetActiveAsync(id, false, CurrentUserId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
    {
        await userService.SetActiveAsync(id, true, CurrentUserId, cancellationToken);
        return NoContent();
    }
}
