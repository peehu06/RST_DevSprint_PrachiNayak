namespace ExamSphere.Api.Models;

public sealed class ExamResult
{
    public int Id { get; set; }
    public int ExamAttemptId { get; set; }
    public ExamAttempt ExamAttempt { get; set; } = null!;
    public decimal TotalMarks { get; set; }
    public decimal ObtainedMarks { get; set; }
    public decimal Percentage { get; set; }
    public int CorrectAnswers { get; set; }
    public int IncorrectAnswers { get; set; }
    public int UnansweredQuestions { get; set; }
    public bool IsPassed { get; set; }
    public bool IsPublished { get; set; }
    public DateTime CalculatedAtUtc { get; set; } = DateTime.UtcNow;
}
