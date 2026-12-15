namespace ExamSphere.Api.Models;

public sealed class ExamQuestion
{
    public int Id { get; set; }
    public int ExaminationId { get; set; }
    public Examination Examination { get; set; } = null!;
    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public int SortOrder { get; set; }
}
