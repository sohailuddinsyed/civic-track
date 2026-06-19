using IssueTracker.API.Models;
using Microsoft.EntityFrameworkCore;

namespace IssueTracker.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Issue> Issues => Set<Issue>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.Username).IsRequired().HasMaxLength(100);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(200);
            entity.Property(u => u.PasswordHash).IsRequired();
            entity.Property(u => u.Role).IsRequired().HasMaxLength(50);
        });

        modelBuilder.Entity<Issue>(entity =>
        {
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Title).IsRequired().HasMaxLength(300);

            entity.Property(i => i.Status)
                .HasConversion<string>();

            entity.Property(i => i.Priority)
                .HasConversion<string>();

            // CreatedByUserId — required FK, restrict delete
            entity.HasOne(i => i.CreatedByUser)
                .WithMany(u => u.CreatedIssues)
                .HasForeignKey(i => i.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // AssignedUserId — nullable FK, set null on delete
            entity.HasOne(i => i.AssignedUser)
                .WithMany(u => u.AssignedIssues)
                .HasForeignKey(i => i.AssignedUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
