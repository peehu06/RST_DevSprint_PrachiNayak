using ExamSphere.Api.Data;
using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Services;

public sealed class UserService(
    ApplicationDbContext db,
    IPasswordHasher<User> passwordHasher,
    TimeProvider timeProvider) : IUserService
{
    public async Task<IReadOnlyList<UserSummary>> GetAllAsync(UserRole? role, string? search, CancellationToken cancellationToken)
    {
        var query = db.Users.AsNoTracking();
        if (role.HasValue) query = query.Where(x => x.Role == role.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.FullName.Contains(term) || x.Email.Contains(term));
        }

        var users = await query.OrderBy(x => x.FullName).ToListAsync(cancellationToken);
        return users.Select(ToSummary).ToList();
    }

    public async Task<UserSummary> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw DomainException.NotFound("User was not found.");
        return ToSummary(user);
    }

    public async Task<UserSummary> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        ValidateRole(request.Role);
        var email = NormalizeEmail(request.Email);
        if (await db.Users.AnyAsync(x => x.Email == email, cancellationToken))
        {
            throw DomainException.Conflict("An account with this email already exists.");
        }

        var user = new User
        {
            FullName = NormalizeName(request.FullName),
            Email = email,
            Role = request.Role,
            CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime,
            IsActive = true
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        return ToSummary(user);
    }

    public async Task<UserSummary> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        ValidateRole(request.Role);
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw DomainException.NotFound("User was not found.");
        var email = NormalizeEmail(request.Email);
        if (await db.Users.AnyAsync(x => x.Id != id && x.Email == email, cancellationToken))
        {
            throw DomainException.Conflict("An account with this email already exists.");
        }

        if (user.IsActive && user.Role == UserRole.Administrator && request.Role != UserRole.Administrator)
        {
            await EnsureAnotherAdministratorExistsAsync(user.Id, cancellationToken);
        }

        user.FullName = NormalizeName(request.FullName);
        user.Email = email;
        user.Role = request.Role;
        user.UpdatedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        }

        await db.SaveChangesAsync(cancellationToken);
        return ToSummary(user);
    }

    public async Task SetActiveAsync(int id, bool isActive, int currentUserId, CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw DomainException.NotFound("User was not found.");
        if (user.IsActive == isActive) return;

        if (!isActive && id == currentUserId)
        {
            throw DomainException.Conflict("You cannot deactivate your own account.");
        }

        if (!isActive && user.Role == UserRole.Administrator)
        {
            await EnsureAnotherAdministratorExistsAsync(user.Id, cancellationToken);
        }

        user.IsActive = isActive;
        user.UpdatedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureAnotherAdministratorExistsAsync(int excludedUserId, CancellationToken cancellationToken)
    {
        if (!await db.Users.AnyAsync(
                x => x.Id != excludedUserId && x.IsActive && x.Role == UserRole.Administrator,
                cancellationToken))
        {
            throw DomainException.Conflict("At least one active administrator must remain.");
        }
    }

    private static void ValidateRole(UserRole role)
    {
        if (!Enum.IsDefined(role)) throw DomainException.BadRequest("Role is not valid.");
    }

    private static string NormalizeEmail(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        if (normalized.Length == 0) throw DomainException.BadRequest("Email is required.");
        return normalized;
    }

    private static string NormalizeName(string name)
    {
        var normalized = name.Trim();
        if (normalized.Length == 0) throw DomainException.BadRequest("Full name is required.");
        return normalized;
    }

    private static UserSummary ToSummary(User user) => new(
        user.Id, user.FullName, user.Email, user.Role.ToString(), user.IsActive, user.CreatedAtUtc);
}
