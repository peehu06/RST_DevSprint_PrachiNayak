using System.ComponentModel.DataAnnotations;

namespace ExamSphere.Api.Models;

public sealed class Examination
{
    public int Id { get; set; }

    [MaxLength(160)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(3000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(3000)]
    public string Instructions { get; set; } = string.Empty;

    public int SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
    public int CreatedByUserId { get; set; }
    public User CreatedBy { get; set; } = null!;
    public decimal TotalMarks { get; set; }
    public decimal PassingMarks { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public int? DurationMinutes { get; set; }
    public bool IsPublished { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PublishedAtUtc { get; set; }
    public ICollection<ExamQuestion> Questions { get; set; } = new List<ExamQuestion>();
    public ICollection<ExamAssignment> Assignments { get; set; } = new List<ExamAssignment>();
}
