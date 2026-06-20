using AutoMapper;
using IssueTracker.API.DTOs;
using IssueTracker.API.Exceptions;
using IssueTracker.API.Models;
using IssueTracker.API.Profiles;
using IssueTracker.API.Repositories;
using IssueTracker.API.Services;
using Moq;

namespace IssueTracker.Tests.Issues;

public class IssueServiceTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static IMapper BuildMapper()
    {
        var cfg = new MapperConfiguration(c => c.AddProfile<MappingProfile>());
        return cfg.CreateMapper();
    }

    private static IssueService Build(IIssueRepository issues, IUserRepository? users = null)
    {
        users ??= new Mock<IUserRepository>().Object;
        return new IssueService(issues, users, BuildMapper());
    }

    private static Issue MakeIssue(int id = 1, int createdBy = 10, int? assignedTo = null) => new()
    {
        Id              = id,
        Title           = "Test issue",
        Description     = "desc",
        Status          = IssueStatus.Open,
        Priority        = IssuePriority.Medium,
        CreatedByUserId = createdBy,
        AssignedUserId  = assignedTo,
        CreatedAt       = DateTime.UtcNow,
        UpdatedAt       = DateTime.UtcNow
    };

    // ── CreateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_Success_StatusIsOpenAndCreatedAtEqualsUpdatedAt()
    {
        var issueRepo = new Mock<IIssueRepository>();
        issueRepo.Setup(r => r.AddAsync(It.IsAny<Issue>()))
            .ReturnsAsync((Issue i) => { i.Id = 1; return i; });
        issueRepo.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync((int _) => MakeIssue(1));

        var sut = Build(issueRepo.Object);
        var dto = new CreateIssueDto("Title", "desc", IssuePriority.Low, null);

        Issue? saved = null;
        issueRepo.Setup(r => r.AddAsync(It.IsAny<Issue>()))
            .Callback<Issue>(i => saved = i)
            .ReturnsAsync((Issue i) => { i.Id = 1; return i; });
        issueRepo.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(() => saved!);

        await sut.CreateAsync(dto, createdByUserId: 10);

        Assert.Equal(IssueStatus.Open, saved!.Status);
        Assert.Equal(saved.CreatedAt, saved.UpdatedAt);
    }

    [Fact]
    public async Task CreateAsync_InvalidAssignedUserId_ThrowsNotFoundException()
    {
        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.ExistsAsync(99)).ReturnsAsync(false);

        var sut = Build(new Mock<IIssueRepository>().Object, userRepo.Object);
        var dto = new CreateIssueDto("Title", "desc", IssuePriority.Low, 99);

        await Assert.ThrowsAsync<NotFoundException>(() => sut.CreateAsync(dto, 1));
    }

    // ── GetIssuesAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetIssuesAsync_Admin_ReturnsAllIssues()
    {
        var all = new List<Issue> { MakeIssue(1), MakeIssue(2), MakeIssue(3) };
        var issueRepo = new Mock<IIssueRepository>();
        issueRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(all);

        var result = await Build(issueRepo.Object).GetIssuesAsync(userId: 1, role: "Admin");

        Assert.Equal(3, result.Count());
    }

    [Fact]
    public async Task GetIssuesAsync_User_ReturnsOnlyAssignedIssues()
    {
        var assigned = new List<Issue> { MakeIssue(1, assignedTo: 5) };
        var issueRepo = new Mock<IIssueRepository>();
        issueRepo.Setup(r => r.GetByAssignedUserAsync(5)).ReturnsAsync(assigned);

        var result = await Build(issueRepo.Object).GetIssuesAsync(userId: 5, role: "User");

        Assert.Single(result);
    }

    // ── UpdateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ByOwner_Succeeds()
    {
        var issue = MakeIssue(1, createdBy: 10);
        var issueRepo = new Mock<IIssueRepository>();
        issueRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(issue);
        issueRepo.Setup(r => r.UpdateAsync(It.IsAny<Issue>())).Returns(Task.CompletedTask);

        var dto = new UpdateIssueDto("Updated", "desc", IssueStatus.InProgress, IssuePriority.High, null);
        var result = await Build(issueRepo.Object).UpdateAsync(1, dto, requestingUserId: 10, role: "User");

        Assert.Equal("Updated", result.Title);
    }

    [Fact]
    public async Task UpdateAsync_ByNonOwnerUser_ThrowsForbiddenException()
    {
        var issue = MakeIssue(1, createdBy: 10);
        var issueRepo = new Mock<IIssueRepository>();
        issueRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(issue);

        var dto = new UpdateIssueDto("Updated", "desc", IssueStatus.Open, IssuePriority.Low, null);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => Build(issueRepo.Object).UpdateAsync(1, dto, requestingUserId: 99, role: "User"));
    }

    [Fact]
    public async Task UpdateAsync_ByAdmin_SucceedsOnAnyIssue()
    {
        var issue = MakeIssue(1, createdBy: 10);
        var issueRepo = new Mock<IIssueRepository>();
        issueRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(issue);
        issueRepo.Setup(r => r.UpdateAsync(It.IsAny<Issue>())).Returns(Task.CompletedTask);

        var dto = new UpdateIssueDto("Admin update", "desc", IssueStatus.Resolved, IssuePriority.Critical, null);
        var result = await Build(issueRepo.Object).UpdateAsync(1, dto, requestingUserId: 99, role: "Admin");

        Assert.Equal("Admin update", result.Title);
    }

    [Fact]
    public async Task UpdateAsync_SetsUpdatedAtToUtcNow()
    {
        var before = DateTime.UtcNow.AddSeconds(-1);
        var issue  = MakeIssue(1, createdBy: 10);
        issue.UpdatedAt = before;

        var issueRepo = new Mock<IIssueRepository>();
        issueRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(issue);
        issueRepo.Setup(r => r.UpdateAsync(It.IsAny<Issue>()))
            .Callback<Issue>(i => { /* capture mutated issue */ })
            .Returns(Task.CompletedTask);

        var dto = new UpdateIssueDto("T", "d", IssueStatus.Open, IssuePriority.Low, null);
        await Build(issueRepo.Object).UpdateAsync(1, dto, requestingUserId: 10, role: "User");

        Assert.True(issue.UpdatedAt > before);
    }

    // ── DeleteAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_NonExistent_ThrowsNotFoundException()
    {
        var issueRepo = new Mock<IIssueRepository>();
        issueRepo.Setup(r => r.ExistsAsync(999)).ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(
            () => Build(issueRepo.Object).DeleteAsync(999));
    }

    // ── GetByStatusAsync ──────────────────────────────────────────────────────

    [Fact]
    public async Task GetByStatusAsync_InvalidStatus_ThrowsBadRequestException()
    {
        await Assert.ThrowsAsync<BadRequestException>(
            () => Build(new Mock<IIssueRepository>().Object).GetByStatusAsync("NotAStatus"));
    }

    [Fact]
    public async Task GetByStatusAsync_ValidStatus_ReturnsFilteredIssues()
    {
        var open = new List<Issue> { MakeIssue(1) };
        var issueRepo = new Mock<IIssueRepository>();
        issueRepo.Setup(r => r.GetByStatusAsync(IssueStatus.Open)).ReturnsAsync(open);

        var result = await Build(issueRepo.Object).GetByStatusAsync("Open");

        Assert.Single(result);
    }
}
