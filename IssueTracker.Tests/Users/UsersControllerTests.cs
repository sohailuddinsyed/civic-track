using IssueTracker.API.Controllers;
using IssueTracker.API.DTOs;
using IssueTracker.API.Exceptions;
using IssueTracker.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace IssueTracker.Tests.Users;

/// <summary>
/// Verifies HTTP response codes for UsersController and presence of Admin-only authorization.
/// Role enforcement at runtime is handled by ASP.NET middleware; attribute presence is verified here.
/// </summary>
public class UsersControllerTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static UserProfileDto MakeDto(int id = 1) =>
        new(id, $"user{id}", $"user{id}@example.com", "User", DateTime.UtcNow);

    private static UsersController BuildController(IUserService svc) =>
        new(svc);

    // ── Controller-level [Authorize(Roles="Admin")] ───────────────────────────

    [Fact]
    public void Controller_HasAdminRoleAuthorizeAttribute()
    {
        var attr = typeof(UsersController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: false)
            .Cast<AuthorizeAttribute>()
            .FirstOrDefault();

        Assert.NotNull(attr);
        Assert.Equal("Admin", attr!.Roles);
    }

    // ── GET /api/users → 200 ─────────────────────────────────────────────────

    [Fact]
    public async Task GetAll_Admin_Returns200WithUsers()
    {
        var svc = new Mock<IUserService>();
        svc.Setup(s => s.GetAllAsync()).ReturnsAsync(new[] { MakeDto(1), MakeDto(2) });

        var result = await BuildController(svc.Object).GetAll() as OkObjectResult;

        Assert.Equal(200, result!.StatusCode);
        var items = Assert.IsAssignableFrom<IEnumerable<UserProfileDto>>(result.Value);
        Assert.Equal(2, items.Count());
    }

    // ── GET /api/users/{id} → 200 / 404 ──────────────────────────────────────

    [Fact]
    public async Task GetById_Found_Returns200()
    {
        var svc = new Mock<IUserService>();
        svc.Setup(s => s.GetByIdAsync(1)).ReturnsAsync(MakeDto(1));

        var result = await BuildController(svc.Object).GetById(1) as OkObjectResult;

        Assert.Equal(200, result!.StatusCode);
    }

    [Fact]
    public async Task GetById_NotFound_ThrowsNotFoundException()
    {
        var svc = new Mock<IUserService>();
        svc.Setup(s => s.GetByIdAsync(99)).ThrowsAsync(new NotFoundException("not found"));

        await Assert.ThrowsAsync<NotFoundException>(
            () => BuildController(svc.Object).GetById(99));
    }

    // ── PUT /api/users/{id} → 200 / 404 ──────────────────────────────────────

    [Fact]
    public async Task Update_Valid_Returns200()
    {
        var svc = new Mock<IUserService>();
        var dto = new UpdateUserDto("newname", "new@example.com", "Admin");
        svc.Setup(s => s.UpdateAsync(1, dto)).ReturnsAsync(MakeDto(1));

        var result = await BuildController(svc.Object).Update(1, dto) as OkObjectResult;

        Assert.Equal(200, result!.StatusCode);
    }

    [Fact]
    public async Task Update_NotFound_ThrowsNotFoundException()
    {
        var svc = new Mock<IUserService>();
        var dto = new UpdateUserDto("x", "x@example.com", "User");
        svc.Setup(s => s.UpdateAsync(99, dto)).ThrowsAsync(new NotFoundException("not found"));

        await Assert.ThrowsAsync<NotFoundException>(
            () => BuildController(svc.Object).Update(99, dto));
    }

    // ── DELETE /api/users/{id} → 204 / 404 ───────────────────────────────────

    [Fact]
    public async Task Delete_Existing_Returns204()
    {
        var svc = new Mock<IUserService>();
        svc.Setup(s => s.DeleteAsync(1)).Returns(Task.CompletedTask);

        var result = await BuildController(svc.Object).Delete(1) as NoContentResult;

        Assert.Equal(204, result!.StatusCode);
    }

    [Fact]
    public async Task Delete_NotFound_ThrowsNotFoundException()
    {
        var svc = new Mock<IUserService>();
        svc.Setup(s => s.DeleteAsync(99)).ThrowsAsync(new NotFoundException("not found"));

        await Assert.ThrowsAsync<NotFoundException>(
            () => BuildController(svc.Object).Delete(99));
    }
}
