using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
}
