using ExamSphere.Api.Data;
using ExamSphere.Api.DTOs;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Services;

public sealed class SubjectService(ApplicationDbContext db, TimeProvider timeProvider) : ISubjectService
{
    public async Task<IReadOnlyList<SubjectResponse>> GetAllAsync(UserRole role, int userId, CancellationToken cancellationToken)
    {
        var query = db.Subjects.AsNoTracking();
        if (role != UserRole.Administrator) query = query.Where(x => x.OwnerUserId == userId);
        var subjects = await query.OrderBy(x => x.Name).ToListAsync(cancellationToken);
        return subjects.Select(ToResponse).ToList();
    }

    public async Task<SubjectResponse> GetByIdAsync(int id, UserRole role, int userId, CancellationToken cancellationToken)
    {
        var subject = await db.Subjects.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw DomainException.NotFound("Subject was not found.");
        EnsureOwner(subject, role, userId);
        return ToResponse(subject);
    }

    public async Task<SubjectResponse> CreateAsync(SubjectRequest request, UserRole role, int userId, CancellationToken cancellationToken)
    {
        EnsureManagerRole(role);
        var name = NormalizeName(request.Name);
        if (await db.Subjects.AnyAsync(x => x.OwnerUserId == userId && x.Name == name, cancellationToken))
        {
            throw DomainException.Conflict("You already have a subject with this name.");
        }

        var subject = new Subject
        {
            Name = name,
            Description = request.Description.Trim(),
            OwnerUserId = userId,
            CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime
        };
        db.Subjects.Add(subject);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(subject);
    }

    public async Task<SubjectResponse> UpdateAsync(int id, SubjectRequest request, UserRole role, int userId, CancellationToken cancellationToken)
    {
        var subject = await db.Subjects.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw DomainException.NotFound("Subject was not found.");
        EnsureOwner(subject, role, userId);
        var name = NormalizeName(request.Name);
        if (await db.Subjects.AnyAsync(x => x.Id != id && x.OwnerUserId == subject.OwnerUserId && x.Name == name, cancellationToken))
        {
            throw DomainException.Conflict("You already have a subject with this name.");
        }

        subject.Name = name;
        subject.Description = request.Description.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(subject);
    }

    public async Task DeactivateAsync(int id, UserRole role, int userId, CancellationToken cancellationToken)
    {
        var subject = await db.Subjects.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw DomainException.NotFound("Subject was not found.");
        EnsureOwner(subject, role, userId);
        subject.IsActive = false;
        await db.SaveChangesAsync(cancellationToken);
    }

    private static void EnsureOwner(Subject subject, UserRole role, int userId)
    {
        EnsureManagerRole(role);
        if (role != UserRole.Administrator && subject.OwnerUserId != userId)
        {
            throw DomainException.Forbidden();
        }
    }

    private static void EnsureManagerRole(UserRole role)
    {
        if (role is not (UserRole.Administrator or UserRole.Examiner)) throw DomainException.Forbidden();
    }

    private static string NormalizeName(string name)
    {
        var value = name.Trim();
        if (value.Length == 0) throw DomainException.BadRequest("Subject name is required.");
        return value;
    }

    private static SubjectResponse ToResponse(Subject subject) => new(
        subject.Id, subject.Name, subject.Description, subject.OwnerUserId, subject.IsActive, subject.CreatedAtUtc);
}
