using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Api.Controllers;

[ApiController]
[Route("api/student/exams")]
[Authorize(Roles = "Student")]
public sealed class StudentExamsController(IExamAttemptService attemptService) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<StudentExamSummary>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentExamSummary>>> Get(CancellationToken cancellationToken)
    {
        return Ok(await attemptService.GetStudentExamsAsync(CurrentUserId, cancellationToken));
    }
}
