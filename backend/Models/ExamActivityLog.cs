namespace ExamSphere.Api.Models;

public sealed class ExamActivityLog
{
    public int Id { get; set; }
    public int ExamAttemptId { get; set; }
    public ExamAttempt ExamAttempt { get; set; } = null!;
    public BrowserActivityType EventType { get; set; }
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    public bool WarningShown { get; set; }
}
