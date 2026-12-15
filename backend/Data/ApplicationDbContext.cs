using ExamSphere.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuestionOption> QuestionOptions => Set<QuestionOption>();
    public DbSet<Examination> Examinations => Set<Examination>();
    public DbSet<ExamQuestion> ExamQuestions => Set<ExamQuestion>();
    public DbSet<ExamAssignment> ExamAssignments => Set<ExamAssignment>();
    public DbSet<ExamAttempt> ExamAttempts => Set<ExamAttempt>();
    public DbSet<StudentAnswer> StudentAnswers => Set<StudentAnswer>();
    public DbSet<ExamResult> ExamResults => Set<ExamResult>();
    public DbSet<ExamActivityLog> ExamActivityLogs => Set<ExamActivityLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(x => x.Email).IsUnique();
            entity.Property(x => x.Role).HasConversion<string>().HasMaxLength(32);
        });

        modelBuilder.Entity<Subject>(entity =>
        {
            entity.HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
            entity.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Question>(entity =>
        {
            entity.Property(x => x.Marks).HasPrecision(8, 2);
            entity.Property(x => x.Difficulty).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(x => new { x.SubjectId, x.IsArchived });
            entity.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<QuestionOption>(entity =>
        {
            entity.HasIndex(x => new { x.QuestionId, x.SortOrder }).IsUnique();
            entity.HasIndex(x => x.QuestionId).IsUnique().HasFilter("\"IsCorrect\" = true");
            entity.HasOne(x => x.Question).WithMany(x => x.Options).HasForeignKey(x => x.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Examination>(entity =>
        {
            entity.Property(x => x.TotalMarks).HasPrecision(8, 2);
            entity.Property(x => x.PassingMarks).HasPrecision(8, 2);
            entity.HasIndex(x => new { x.StartsAtUtc, x.EndsAtUtc });
            entity.ToTable(table => table.HasCheckConstraint("CK_Examinations_Window", "\"EndsAtUtc\" > \"StartsAtUtc\""));
            entity.ToTable(table => table.HasCheckConstraint("CK_Examinations_Marks", "\"TotalMarks\" > 0 AND \"PassingMarks\" >= 0 AND \"PassingMarks\" <= \"TotalMarks\""));
            entity.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExamQuestion>(entity =>
        {
            entity.HasIndex(x => new { x.ExaminationId, x.QuestionId }).IsUnique();
            entity.HasIndex(x => new { x.ExaminationId, x.SortOrder }).IsUnique();
            entity.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExamAssignment>(entity =>
        {
            entity.HasIndex(x => new { x.ExaminationId, x.StudentId }).IsUnique();
            entity.HasIndex(x => x.StudentId);
            entity.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.AssignedBy).WithMany().HasForeignKey(x => x.AssignedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExamAttempt>(entity =>
        {
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(x => x.SubmissionMode).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(x => new { x.ExaminationId, x.StudentId }).IsUnique();
            entity.HasIndex(x => new { x.Status, x.DeadlineAtUtc });
            entity.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StudentAnswer>(entity =>
        {
            entity.HasIndex(x => new { x.ExamAttemptId, x.QuestionId }).IsUnique();
            entity.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.SelectedOption).WithMany().HasForeignKey(x => x.SelectedOptionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExamResult>(entity =>
        {
            entity.Property(x => x.TotalMarks).HasPrecision(8, 2);
            entity.Property(x => x.ObtainedMarks).HasPrecision(8, 2);
            entity.Property(x => x.Percentage).HasPrecision(6, 2);
            entity.HasIndex(x => x.ExamAttemptId).IsUnique();
        });

        modelBuilder.Entity<ExamActivityLog>(entity =>
        {
            entity.Property(x => x.EventType).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(x => new { x.ExamAttemptId, x.ReceivedAtUtc });
        });
    }
}
