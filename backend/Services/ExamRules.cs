namespace ExamSphere.Api.Services;

public static class ExamRules
{
    public static bool IsBeforeDeadline(DateTime nowUtc, DateTime deadlineAtUtc) => nowUtc < deadlineAtUtc;

    public static DateTime CalculateDeadline(DateTime startedAtUtc, DateTime scheduledEndsAtUtc, int? durationMinutes)
    {
        if (scheduledEndsAtUtc <= startedAtUtc)
        {
            throw DomainException.BadRequest("The scheduled examination end must be after the attempt start.");
        }

        if (durationMinutes is null) return scheduledEndsAtUtc;
        if (durationMinutes <= 0)
        {
            throw DomainException.BadRequest("Examination duration must be greater than zero minutes.");
        }

        DateTime individualDeadline;
        try
        {
            individualDeadline = startedAtUtc.AddMinutes(durationMinutes.Value);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw DomainException.BadRequest("Examination duration is outside the supported range.");
        }

        return individualDeadline < scheduledEndsAtUtc ? individualDeadline : scheduledEndsAtUtc;
    }

    public static void EnsureEligibleToStart(
        DateTime nowUtc,
        DateTime startsAtUtc,
        DateTime endsAtUtc,
        bool isPublished,
        bool hasActiveAssignment)
    {
        if (!hasActiveAssignment) throw DomainException.NotFound("No assigned examination was found.");
        if (!isPublished) throw DomainException.Conflict("This examination is not published.");
        if (nowUtc < startsAtUtc) throw DomainException.Conflict("This examination has not started yet.");
        if (nowUtc >= endsAtUtc) throw DomainException.Conflict("This examination has ended.");
    }
}
