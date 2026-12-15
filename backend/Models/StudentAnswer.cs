namespace ExamSphere.Api.Models;

public sealed class StudentAnswer
{
    public int Id { get; set; }
    public int ExamAttemptId { get; set; }
    public ExamAttempt ExamAttempt { get; set; } = null!;
    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public int? SelectedOptionId { get; set; }
    public QuestionOption? SelectedOption { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
