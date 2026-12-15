using System.Security.Claims;
using ExamSphere.Api.Models;
using ExamSphere.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Api.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    protected int CurrentUserId
    {
        get
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var id) ? id : throw DomainException.Unauthorized();
        }
    }

    protected UserRole CurrentUserRole
    {
        get
        {
            var value = User.FindFirstValue(ClaimTypes.Role);
            return Enum.TryParse<UserRole>(value, out var role) ? role : throw DomainException.Forbidden();
        }
    }
}
