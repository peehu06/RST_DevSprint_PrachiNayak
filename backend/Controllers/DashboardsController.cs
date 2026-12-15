using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Api.Controllers;

[ApiController]
[Route("api/dashboards")]
[Authorize(Roles = "Administrator,Examiner,Student")]
public sealed class DashboardsController(IDashboardService dashboardService) : ApiControllerBase
{
    [HttpGet("admin")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType<AdminDashboardResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminDashboardResponse>> GetAdmin(CancellationToken cancellationToken)
    {
        return Ok(await dashboardService.GetAdminAsync(cancellationToken));
    }

    [HttpGet("examiner")]
    [Authorize(Roles = "Examiner")]
    [ProducesResponseType<ExaminerDashboardResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ExaminerDashboardResponse>> GetExaminer(CancellationToken cancellationToken)
    {
        return Ok(await dashboardService.GetExaminerAsync(CurrentUserId, cancellationToken));
    }

    [HttpGet("student")]
    [Authorize(Roles = "Student")]
    [ProducesResponseType<StudentDashboardResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDashboardResponse>> GetStudent(CancellationToken cancellationToken)
    {
        return Ok(await dashboardService.GetStudentAsync(CurrentUserId, cancellationToken));
    }
}
