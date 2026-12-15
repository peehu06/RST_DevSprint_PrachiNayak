namespace ExamSphere.Api.Models;

public sealed class ExamAttempt
{
    public int Id { get; set; }
    public int ExaminationId { get; set; }
    public Examination Examination { get; set; } = null!;
    public int StudentId { get; set; }
    public User Student { get; set; } = null!;
    public AttemptStatus Status { get; set; } = AttemptStatus.Active;
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime DeadlineAtUtc { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public SubmissionMode? SubmissionMode { get; set; }
    public ICollection<StudentAnswer> Answers { get; set; } = new List<StudentAnswer>();
    public ExamResult? Result { get; set; }
}
