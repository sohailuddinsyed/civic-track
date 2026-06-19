using IssueTracker.API.Models;
using Microsoft.EntityFrameworkCore;

namespace IssueTracker.API.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await SeedUsersAsync(db);
        await SeedIssuesAsync(db);
    }

    private static async Task SeedUsersAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync())
            return;

        var users = new List<User>
        {
            new()
            {
                Username = "admin",
                Email = "admin@issuetracker.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                Role = "Admin",
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Username = "alice",
                Email = "alice@issuetracker.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Alice@123"),
                Role = "User",
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Username = "bob",
                Email = "bob@issuetracker.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Bob@123"),
                Role = "User",
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Username = "carol",
                Email = "carol@issuetracker.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Carol@123"),
                Role = "User",
                CreatedAt = DateTime.UtcNow
            }
        };

        db.Users.AddRange(users);
        await db.SaveChangesAsync();
    }

    private static async Task SeedIssuesAsync(AppDbContext db)
    {
        if (await db.Issues.AnyAsync())
            return;

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var users = await db.Users.Where(u => u.Role == "User").ToListAsync();

        var now = DateTime.UtcNow;

        var issues = new List<Issue>
        {
            new() { Title = "Login page crashes on mobile", Description = "Safari on iOS causes a blank screen after login.", Status = IssueStatus.Open, Priority = IssuePriority.Critical, CreatedByUserId = admin.Id, AssignedUserId = users[0].Id, CreatedAt = now, UpdatedAt = now },
            new() { Title = "Add dark mode support", Description = "Users have requested a dark theme option.", Status = IssueStatus.Open, Priority = IssuePriority.Low, CreatedByUserId = users[0].Id, AssignedUserId = users[1].Id, CreatedAt = now, UpdatedAt = now },
            new() { Title = "Pagination on issue list", Description = "Issue list should support page-based navigation.", Status = IssueStatus.InProgress, Priority = IssuePriority.Medium, CreatedByUserId = users[0].Id, AssignedUserId = users[0].Id, CreatedAt = now, UpdatedAt = now },
            new() { Title = "Email notifications on assignment", Description = "Send email when an issue is assigned to a user.", Status = IssueStatus.InProgress, Priority = IssuePriority.High, CreatedByUserId = admin.Id, AssignedUserId = users[1].Id, CreatedAt = now, UpdatedAt = now },
            new() { Title = "Fix broken unit tests in CI", Description = "Three tests are failing intermittently in CI pipeline.", Status = IssueStatus.InProgress, Priority = IssuePriority.High, CreatedByUserId = users[1].Id, AssignedUserId = users[2].Id, CreatedAt = now, UpdatedAt = now },
            new() { Title = "Update dependencies to latest", Description = "Several NuGet packages are outdated.", Status = IssueStatus.Resolved, Priority = IssuePriority.Low, CreatedByUserId = users[1].Id, AssignedUserId = null, CreatedAt = now, UpdatedAt = now },
            new() { Title = "Dashboard counts are incorrect", Description = "Open count shows wrong number after bulk delete.", Status = IssueStatus.Resolved, Priority = IssuePriority.Medium, CreatedByUserId = admin.Id, AssignedUserId = users[0].Id, CreatedAt = now, UpdatedAt = now },
            new() { Title = "Add CSV export for issues", Description = "Admin should be able to export all issues as CSV.", Status = IssueStatus.Open, Priority = IssuePriority.Medium, CreatedByUserId = users[2].Id, AssignedUserId = users[2].Id, CreatedAt = now, UpdatedAt = now },
            new() { Title = "Audit log for user deletions", Description = "Track when and by whom a user was deleted.", Status = IssueStatus.Closed, Priority = IssuePriority.High, CreatedByUserId = admin.Id, AssignedUserId = null, CreatedAt = now, UpdatedAt = now },
            new() { Title = "Performance regression on GetAll", Description = "GetAll issues endpoint is slow with 10k+ records.", Status = IssueStatus.Closed, Priority = IssuePriority.Critical, CreatedByUserId = users[0].Id, AssignedUserId = users[1].Id, CreatedAt = now, UpdatedAt = now }
        };

        db.Issues.AddRange(issues);
        await db.SaveChangesAsync();
    }
}
