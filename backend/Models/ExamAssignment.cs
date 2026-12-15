namespace ExamSphere.Api.Models;

public sealed class ExamAssignment
{
    public int Id { get; set; }
    public int ExaminationId { get; set; }
    public Examination Examination { get; set; } = null!;
    public int StudentId { get; set; }
    public User Student { get; set; } = null!;
    public int AssignedByUserId { get; set; }
    public User AssignedBy { get; set; } = null!;
    public bool IsActive { get; set; } = true;
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
}
