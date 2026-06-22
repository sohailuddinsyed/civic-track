using AutoMapper;
using IssueTracker.API.DTOs;
using IssueTracker.API.Exceptions;
using IssueTracker.API.Models;
using IssueTracker.API.Profiles;
using IssueTracker.API.Repositories;
using IssueTracker.API.Services;
using Moq;

namespace IssueTracker.Tests.Users;

public class UserServiceTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static IMapper BuildMapper()
    {
        var cfg = new MapperConfiguration(c => c.AddProfile<MappingProfile>());
        return cfg.CreateMapper();
    }

    private static UserService Build(IUserRepository repo) =>
        new(repo, BuildMapper());

    private static User MakeUser(int id = 1) => new()
    {
        Id           = id,
        Username     = $"user{id}",
        Email        = $"user{id}@example.com",
        PasswordHash = "hash",
        Role         = "User",
        CreatedAt    = DateTime.UtcNow
    };

    // ── GetAllAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ExcludesPasswordHashFromResults()
    {
        var users = new List<User> { MakeUser(1), MakeUser(2) };
        var mock  = new Mock<IUserRepository>();
        mock.Setup(r => r.GetAllAsync()).ReturnsAsync(users);

        var result = (await Build(mock.Object).GetAllAsync()).ToList();

        Assert.Equal(2, result.Count);
        // UserProfileDto does not contain PasswordHash — verified by type contract
        Assert.All(result, dto => Assert.IsType<UserProfileDto>(dto));
        Assert.All(result, dto => Assert.NotNull(dto.Username));
    }

    // ── GetByIdAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_ExistingUser_ReturnsUserProfileDto()
    {
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(MakeUser(1));

        var result = await Build(mock.Object).GetByIdAsync(1);

        Assert.Equal(1, result.Id);
        Assert.Equal("user1", result.Username);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistent_ThrowsNotFoundException()
    {
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => Build(mock.Object).GetByIdAsync(99));
    }

    // ── UpdateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ValidUser_ReturnsUpdatedProfile()
    {
        var user = MakeUser(1);
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(user);
        mock.Setup(r => r.UpdateAsync(It.IsAny<User>())).Returns(Task.CompletedTask);

        var dto    = new UpdateUserDto("newname", "new@example.com", "Admin");
        var result = await Build(mock.Object).UpdateAsync(1, dto);

        Assert.Equal("newname", result.Username);
        Assert.Equal("new@example.com", result.Email);
        Assert.Equal("Admin", result.Role);
    }

    [Fact]
    public async Task UpdateAsync_NonExistent_ThrowsNotFoundException()
    {
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((User?)null);

        var dto = new UpdateUserDto("x", "x@example.com", "User");

        await Assert.ThrowsAsync<NotFoundException>(
            () => Build(mock.Object).UpdateAsync(99, dto));
    }

    // ── DeleteAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_ExistingUser_CallsRepositoryDelete()
    {
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.ExistsAsync(1)).ReturnsAsync(true);
        mock.Setup(r => r.DeleteAsync(1)).Returns(Task.CompletedTask);

        await Build(mock.Object).DeleteAsync(1);

        mock.Verify(r => r.DeleteAsync(1), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_NonExistent_ThrowsNotFoundException()
    {
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.ExistsAsync(99)).ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(
            () => Build(mock.Object).DeleteAsync(99));
    }
}
