using System.ComponentModel.DataAnnotations;

namespace ExamSphere.Api.Models;

public sealed class Question
{
    public int Id { get; set; }
    public int SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
    public int CreatedByUserId { get; set; }
    public User CreatedBy { get; set; } = null!;

    [MaxLength(2000)]
    public string Text { get; set; } = string.Empty;

    public decimal Marks { get; set; }
    public Difficulty Difficulty { get; set; }
    public bool IsArchived { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public ICollection<QuestionOption> Options { get; set; } = new List<QuestionOption>();
}
