using ExamSphere.Api.Models;

namespace ExamSphere.Api.Services;

public static class ResourceAccessRules
{
    public static void EnsureManagerCanAccessOwnedResource(UserRole role, int ownerUserId, int requestingUserId)
    {
        if (role is not (UserRole.Administrator or UserRole.Examiner)) throw DomainException.Forbidden();
        if (role == UserRole.Examiner && ownerUserId != requestingUserId) throw DomainException.Forbidden();
    }

    public static void EnsureAttemptReadAccess(
        UserRole role, int studentId, int subjectOwnerUserId, int requestingUserId)
    {
        if (role == UserRole.Administrator) return;
        if (role == UserRole.Examiner && subjectOwnerUserId == requestingUserId) return;
        if (role == UserRole.Student && studentId == requestingUserId) return;
        throw DomainException.NotFound("Examination attempt was not found.");
    }

    public static void EnsureResultReadAccess(
        UserRole role, int studentId, int subjectOwnerUserId, int requestingUserId, bool isPublished)
    {
        if (role == UserRole.Administrator) return;
        if (role == UserRole.Examiner && subjectOwnerUserId == requestingUserId) return;
        if (role == UserRole.Student && studentId == requestingUserId && isPublished) return;
        throw DomainException.NotFound("Examination result was not found.");
    }
}
