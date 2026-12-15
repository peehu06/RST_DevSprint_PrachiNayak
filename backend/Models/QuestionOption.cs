using System.ComponentModel.DataAnnotations;

namespace ExamSphere.Api.Models;

public sealed class QuestionOption
{
    public int Id { get; set; }
    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;

    [MaxLength(500)]
    public string Text { get; set; } = string.Empty;

    public int SortOrder { get; set; }
    public bool IsCorrect { get; set; }
}
