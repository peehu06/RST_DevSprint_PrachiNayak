using ExamSphere.Api.Services;

namespace ExamSphere.Api.Tests;

public sealed class ExamDeadlineRulesTests
{
    private static readonly DateTime Start = new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ScheduledEnd = Start.AddHours(2);

    [Fact]
    public void UsesScheduledEndWhenNoIndividualDurationIsConfigured()
    {
        Assert.Equal(ScheduledEnd, ExamRules.CalculateDeadline(Start, ScheduledEnd, null));
    }

    [Fact]
    public void UsesEarlierIndividualDeadlineWhenDurationIsShorter()
    {
        Assert.Equal(Start.AddMinutes(45), ExamRules.CalculateDeadline(Start, ScheduledEnd, 45));
    }

    [Fact]
    public void CapsIndividualDurationAtScheduledEnd()
    {
        Assert.Equal(ScheduledEnd, ExamRules.CalculateDeadline(Start, ScheduledEnd, 180));
    }

    [Fact]
    public void RejectsNonPositiveIndividualDuration()
    {
        var exception = Assert.Throws<DomainException>(() => ExamRules.CalculateDeadline(Start, ScheduledEnd, 0));
        Assert.Equal(400, exception.StatusCode);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void RejectsAnswerAtOrAfterThePersistedDeadline(long ticksFromDeadline, bool expectedAllowed)
    {
        var deadline = Start.AddMinutes(45);

        Assert.Equal(expectedAllowed, ExamRules.IsBeforeDeadline(deadline.AddTicks(ticksFromDeadline), deadline));
    }
}

public sealed class ExamEligibilityRulesTests
{
    private static readonly DateTime StartsAt = new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime EndsAt = StartsAt.AddHours(1);

    [Fact]
    public void RejectsUnpublishedExamination()
    {
        var exception = Assert.Throws<DomainException>(() =>
            ExamRules.EnsureEligibleToStart(StartsAt, StartsAt, EndsAt, false, true));
        Assert.Equal(409, exception.StatusCode);
    }

    [Fact]
    public void HidesExaminationWhenStudentHasNoActiveAssignment()
    {
        var exception = Assert.Throws<DomainException>(() =>
            ExamRules.EnsureEligibleToStart(StartsAt, StartsAt, EndsAt, true, false));
        Assert.Equal(404, exception.StatusCode);
    }

    [Fact]
    public void RejectsStartingBeforeScheduledStart()
    {
        var exception = Assert.Throws<DomainException>(() =>
            ExamRules.EnsureEligibleToStart(StartsAt.AddTicks(-1), StartsAt, EndsAt, true, true));
        Assert.Equal(409, exception.StatusCode);
    }

    [Fact]
    public void RejectsStartingAtScheduledEnd()
    {
        var exception = Assert.Throws<DomainException>(() =>
            ExamRules.EnsureEligibleToStart(EndsAt, StartsAt, EndsAt, true, true));
        Assert.Equal(409, exception.StatusCode);
    }

    [Fact]
    public void AllowsAssignedStudentDuringPublishedWindow()
    {
        ExamRules.EnsureEligibleToStart(StartsAt.AddMinutes(1), StartsAt, EndsAt, true, true);
    }
}
