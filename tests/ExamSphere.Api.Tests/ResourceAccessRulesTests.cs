using ExamSphere.Api.Models;
using ExamSphere.Api.Services;

namespace ExamSphere.Api.Tests;

public sealed class ResourceAccessRulesTests
{
    [Fact]
    public void ExaminerCannotManageAnotherExaminersSubject()
    {
        var exception = Assert.Throws<DomainException>(() =>
            ResourceAccessRules.EnsureManagerCanAccessOwnedResource(UserRole.Examiner, ownerUserId: 10, requestingUserId: 11));

        Assert.Equal(403, exception.StatusCode);
    }

    [Fact]
    public void AdministratorCanManageAnyOwnedResource()
    {
        ResourceAccessRules.EnsureManagerCanAccessOwnedResource(UserRole.Administrator, ownerUserId: 10, requestingUserId: 99);
    }

    [Fact]
    public void StudentCannotManageStaffResources()
    {
        var exception = Assert.Throws<DomainException>(() =>
            ResourceAccessRules.EnsureManagerCanAccessOwnedResource(UserRole.Student, ownerUserId: 10, requestingUserId: 10));

        Assert.Equal(403, exception.StatusCode);
    }

    [Fact]
    public void StudentCannotReadAnotherStudentsAttempt()
    {
        var exception = Assert.Throws<DomainException>(() =>
            ResourceAccessRules.EnsureAttemptReadAccess(UserRole.Student, studentId: 10, subjectOwnerUserId: 20, requestingUserId: 11));

        Assert.Equal(404, exception.StatusCode);
    }

    [Fact]
    public void ExaminerCannotReadAnAttemptForAnotherExaminersSubject()
    {
        var exception = Assert.Throws<DomainException>(() =>
            ResourceAccessRules.EnsureAttemptReadAccess(UserRole.Examiner, studentId: 10, subjectOwnerUserId: 20, requestingUserId: 21));

        Assert.Equal(404, exception.StatusCode);
    }

    [Fact]
    public void StudentCannotReadOwnUnpublishedResult()
    {
        var exception = Assert.Throws<DomainException>(() =>
            ResourceAccessRules.EnsureResultReadAccess(UserRole.Student, studentId: 10, subjectOwnerUserId: 20, requestingUserId: 10, isPublished: false));

        Assert.Equal(404, exception.StatusCode);
    }

    [Fact]
    public void StudentCanReadOwnPublishedResult()
    {
        ResourceAccessRules.EnsureResultReadAccess(UserRole.Student, studentId: 10, subjectOwnerUserId: 20, requestingUserId: 10, isPublished: true);
    }
}
