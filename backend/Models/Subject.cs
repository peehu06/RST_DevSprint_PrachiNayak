using System.ComponentModel.DataAnnotations;

namespace ExamSphere.Api.Models;

public sealed class Subject
{
    public int Id { get; set; }

    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public int OwnerUserId { get; set; }
    public User Owner { get; set; } = null!;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
