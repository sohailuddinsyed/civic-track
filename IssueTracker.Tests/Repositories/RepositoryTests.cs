using IssueTracker.API.Data;
using IssueTracker.API.Models;
using IssueTracker.API.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IssueTracker.Tests.Repositories;

/// <summary>
/// Tests for IssueRepository and UserRepository against an in-memory SQLite provider.
/// Requirements: 17.1
/// </summary>
public class RepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly IssueRepository _issueRepo;
    private readonly UserRepository _userRepo;

    // ── Setup ─────────────────────────────────────────────────────────────────

    public RepositoryTests()
    {
        // Keep connection open so the in-memory DB survives across calls
        _connection = new SqliteConnection("Filename=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();

        _issueRepo = new IssueRepository(_db);
        _userRepo = new UserRepository(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private User MakeUser(string username = "testuser", string role = "User")
    {
        var user = new User
        {
            Username = username,
            Email = $"{username}@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("pass"),
            Role = role,
            CreatedAt = DateTime.UtcNow
        };
        _db.Users.Add(user);
        _db.SaveChanges();
        return user;
    }

    private Issue MakeIssue(int createdByUserId, int? assignedUserId = null,
        IssueStatus status = IssueStatus.Open, IssuePriority priority = IssuePriority.Medium)
    {
        var now = DateTime.UtcNow;
        var issue = new Issue
        {
            Title = "Test Issue",
            Description = "Description",
            Status = status,
            Priority = priority,
            CreatedByUserId = createdByUserId,
            AssignedUserId = assignedUserId,
            CreatedAt = now,
            UpdatedAt = now
        };
        _db.Issues.Add(issue);
        _db.SaveChanges();
        return issue;
    }

    // ── UserRepository ────────────────────────────────────────────────────────

    [Fact]
    public async Task UserRepository_GetById_ReturnsUser_WhenExists()
    {
        var user = MakeUser();
        var result = await _userRepo.GetByIdAsync(user.Id);
        Assert.NotNull(result);
        Assert.Equal(user.Id, result!.Id);
    }

    [Fact]
    public async Task UserRepository_GetById_ReturnsNull_WhenNotExists()
    {
        var result = await _userRepo.GetByIdAsync(9999);
        Assert.Null(result);
    }

    [Fact]
    public async Task UserRepository_GetByEmail_ReturnsUser_WhenExists()
    {
        var user = MakeUser("emailuser");
        var result = await _userRepo.GetByEmailAsync("emailuser@example.com");
        Assert.NotNull(result);
        Assert.Equal(user.Id, result!.Id);
    }

    [Fact]
    public async Task UserRepository_GetByEmail_ReturnsNull_WhenNotExists()
    {
        var result = await _userRepo.GetByEmailAsync("nobody@example.com");
        Assert.Null(result);
    }

    [Fact]
    public async Task UserRepository_GetAll_ReturnsAllUsers()
    {
        MakeUser("user1");
        MakeUser("user2");
        MakeUser("user3");

        var result = await _userRepo.GetAllAsync();
        Assert.Equal(3, result.Count());
    }

    [Fact]
    public async Task UserRepository_Add_PersistsUser()
    {
        var user = new User
        {
            Username = "newuser",
            Email = "newuser@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("pass"),
            Role = "User",
            CreatedAt = DateTime.UtcNow
        };

        var added = await _userRepo.AddAsync(user);

        Assert.True(added.Id > 0);
        var fetched = await _userRepo.GetByIdAsync(added.Id);
        Assert.NotNull(fetched);
        Assert.Equal("newuser", fetched!.Username);
    }

    [Fact]
    public async Task UserRepository_Update_PersistsChanges()
    {
        var user = MakeUser("updateme");
        user.Username = "updated";
        await _userRepo.UpdateAsync(user);

        var fetched = await _userRepo.GetByIdAsync(user.Id);
        Assert.Equal("updated", fetched!.Username);
    }

    [Fact]
    public async Task UserRepository_Delete_RemovesUser()
    {
        var user = MakeUser("deleteme");
        await _userRepo.DeleteAsync(user.Id);

        var fetched = await _userRepo.GetByIdAsync(user.Id);
        Assert.Null(fetched);
    }

    [Fact]
    public async Task UserRepository_Delete_NoOp_WhenNotExists()
    {
        // Should not throw
        await _userRepo.DeleteAsync(9999);
    }

    [Fact]
    public async Task UserRepository_Exists_ReturnsTrue_WhenExists()
    {
        var user = MakeUser();
        Assert.True(await _userRepo.ExistsAsync(user.Id));
    }

    [Fact]
    public async Task UserRepository_Exists_ReturnsFalse_WhenNotExists()
    {
        Assert.False(await _userRepo.ExistsAsync(9999));
    }

    // ── IssueRepository ───────────────────────────────────────────────────────

    [Fact]
    public async Task IssueRepository_GetById_ReturnsIssue_WhenExists()
    {
        var user = MakeUser();
        var issue = MakeIssue(user.Id);

        var result = await _issueRepo.GetByIdAsync(issue.Id);

        Assert.NotNull(result);
        Assert.Equal(issue.Id, result!.Id);
        Assert.Equal("Test Issue", result.Title);
    }

    [Fact]
    public async Task IssueRepository_GetById_ReturnsNull_WhenNotExists()
    {
        var result = await _issueRepo.GetByIdAsync(9999);
        Assert.Null(result);
    }

    [Fact]
    public async Task IssueRepository_GetById_IncludesAssignedUser()
    {
        var creator = MakeUser("creator");
        var assignee = MakeUser("assignee");
        var issue = MakeIssue(creator.Id, assignedUserId: assignee.Id);

        var result = await _issueRepo.GetByIdAsync(issue.Id);

        Assert.NotNull(result!.AssignedUser);
        Assert.Equal("assignee", result.AssignedUser!.Username);
    }

    [Fact]
    public async Task IssueRepository_GetAll_ReturnsCorrectCount_AfterSeed()
    {
        var user = MakeUser();
        MakeIssue(user.Id);
        MakeIssue(user.Id);
        MakeIssue(user.Id);

        var result = await _issueRepo.GetAllAsync();

        Assert.Equal(3, result.Count());
    }

    [Fact]
    public async Task IssueRepository_GetAll_ReturnsEmpty_WhenNoIssues()
    {
        var result = await _issueRepo.GetAllAsync();
        Assert.Empty(result);
    }

    [Fact]
    public async Task IssueRepository_GetByStatus_FiltersCorrectly()
    {
        var user = MakeUser();
        MakeIssue(user.Id, status: IssueStatus.Open);
        MakeIssue(user.Id, status: IssueStatus.Open);
        MakeIssue(user.Id, status: IssueStatus.InProgress);
        MakeIssue(user.Id, status: IssueStatus.Resolved);
        MakeIssue(user.Id, status: IssueStatus.Closed);

        var openIssues = await _issueRepo.GetByStatusAsync(IssueStatus.Open);
        var inProgressIssues = await _issueRepo.GetByStatusAsync(IssueStatus.InProgress);
        var resolvedIssues = await _issueRepo.GetByStatusAsync(IssueStatus.Resolved);
        var closedIssues = await _issueRepo.GetByStatusAsync(IssueStatus.Closed);

        Assert.Equal(2, openIssues.Count());
        Assert.Single(inProgressIssues);
        Assert.Single(resolvedIssues);
        Assert.Single(closedIssues);
    }

    [Fact]
    public async Task IssueRepository_GetByStatus_ReturnsOnlyMatchingStatus()
    {
        var user = MakeUser();
        MakeIssue(user.Id, status: IssueStatus.Open);
        MakeIssue(user.Id, status: IssueStatus.Closed);

        var result = await _issueRepo.GetByStatusAsync(IssueStatus.Open);

        Assert.All(result, i => Assert.Equal(IssueStatus.Open, i.Status));
    }

    [Fact]
    public async Task IssueRepository_GetByAssignedUser_ReturnsOnlyAssignedIssues()
    {
        var creator = MakeUser("creator");
        var alice = MakeUser("alice");
        var bob = MakeUser("bob");

        MakeIssue(creator.Id, assignedUserId: alice.Id);
        MakeIssue(creator.Id, assignedUserId: alice.Id);
        MakeIssue(creator.Id, assignedUserId: bob.Id);
        MakeIssue(creator.Id); // unassigned

        var aliceIssues = await _issueRepo.GetByAssignedUserAsync(alice.Id);
        var bobIssues = await _issueRepo.GetByAssignedUserAsync(bob.Id);

        Assert.Equal(2, aliceIssues.Count());
        Assert.Single(bobIssues);
    }

    [Fact]
    public async Task IssueRepository_Add_PersistsIssue()
    {
        var user = MakeUser();
        var now = DateTime.UtcNow;
        var issue = new Issue
        {
            Title = "New Issue",
            Description = "Desc",
            Status = IssueStatus.Open,
            Priority = IssuePriority.High,
            CreatedByUserId = user.Id,
            CreatedAt = now,
            UpdatedAt = now
        };

        var added = await _issueRepo.AddAsync(issue);

        Assert.True(added.Id > 0);
        var fetched = await _issueRepo.GetByIdAsync(added.Id);
        Assert.NotNull(fetched);
        Assert.Equal("New Issue", fetched!.Title);
    }

    [Fact]
    public async Task IssueRepository_Update_PersistsChanges()
    {
        var user = MakeUser();
        var issue = MakeIssue(user.Id);

        issue.Title = "Updated Title";
        issue.Status = IssueStatus.InProgress;
        await _issueRepo.UpdateAsync(issue);

        // Detach to force reload from DB
        _db.Entry(issue).State = EntityState.Detached;
        var fetched = await _issueRepo.GetByIdAsync(issue.Id);

        Assert.Equal("Updated Title", fetched!.Title);
        Assert.Equal(IssueStatus.InProgress, fetched.Status);
    }

    [Fact]
    public async Task IssueRepository_Delete_RemovesIssue()
    {
        var user = MakeUser();
        var issue = MakeIssue(user.Id);

        await _issueRepo.DeleteAsync(issue.Id);

        var fetched = await _issueRepo.GetByIdAsync(issue.Id);
        Assert.Null(fetched);
    }

    [Fact]
    public async Task IssueRepository_Delete_NoOp_WhenNotExists()
    {
        // Should not throw
        await _issueRepo.DeleteAsync(9999);
    }

    [Fact]
    public async Task IssueRepository_Exists_ReturnsTrue_WhenExists()
    {
        var user = MakeUser();
        var issue = MakeIssue(user.Id);

        Assert.True(await _issueRepo.ExistsAsync(issue.Id));
    }

    [Fact]
    public async Task IssueRepository_Exists_ReturnsFalse_WhenNotExists()
    {
        Assert.False(await _issueRepo.ExistsAsync(9999));
    }
}
