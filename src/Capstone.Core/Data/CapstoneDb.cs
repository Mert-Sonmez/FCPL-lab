using Microsoft.EntityFrameworkCore;

namespace Capstone.Core.Data;

public sealed class CapstoneDb(DbContextOptions<CapstoneDb> options) : DbContext(options)
{
    public DbSet<CourseRow> Courses => Set<CourseRow>();
    public DbSet<DepartmentRow> Departments => Set<DepartmentRow>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<CourseRow>(c =>
        {
            c.HasKey(r => r.Position);
            c.HasIndex(r => r.Id).IsUnique();
            c.Property(r => r.Id).IsRequired();
            c.Property(r => r.Kind).IsRequired();
            c.Property(r => r.DisplayName).IsRequired();
            c.Property(r => r.PrerequisitesJson).IsRequired();
            c.HasOne(r => r.Department)
             .WithMany(d => d.Courses)
             .HasForeignKey(r => r.DepartmentPosition)
             .OnDelete(DeleteBehavior.SetNull);
        });

        model.Entity<DepartmentRow>(d =>
        {
            d.HasKey(r => r.Position);
            d.HasIndex(r => r.Name).IsUnique();
            d.Property(r => r.Name).IsRequired();
        });
    }
}
