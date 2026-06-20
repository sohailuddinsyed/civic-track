using System.Security.Claims;
using IssueTracker.API.Controllers;
using IssueTracker.API.DTOs;
using IssueTracker.API.Exceptions;
using IssueTracker.API.Models;
using IssueTracker.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace IssueTracker.Tests.Issues;

/// <summary>
/// Controller tests that verify HTTP response codes for all endpoints.
/// Uses mocked IIssueService to isolate controller logic from service logic.
/// </summary>
public class IssuesControllerTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static IssueDto MakeDto(int id = 1) => new(
        id, "Title", "desc", IssueStatus.Open, IssuePriority.Medium,
        null, null, 10, DateTime.UtcNow, DateTime.UtcNow);

    private static IssuesController BuildController(IIssueService svc, int userId = 1, string role = "User")
    {
        var controller = new IssuesController(svc);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Role, role)
        };
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
            }
        };
        return controller;
    }

    // ── GET /api/issues ───────────────────────────────────────────────────────

    [Fact]
    public async Task GetAll_Admin_Returns200WithAllIssues()
    {
        var svc = new Mock<IIssueService>();
        svc.Setup(s => s.GetIssuesAsync(1, "Admin"))
            .ReturnsAsync(new[] { MakeDto(1), MakeDto(2) });

        var result = await BuildController(svc.Object, 1, "Admin").GetAll() as OkObjectResult;

        Assert.Equal(200, result!.StatusCode);
    }

    [Fact]
    public async Task GetAll_User_Returns200WithAssignedIssues()
    {
        var svc = new Mock<IIssueService>();
        svc.Setup(s => s.GetIssuesAsync(5, "User"))
            .ReturnsAsync(new[] { MakeDto(1) });

        var result = await BuildController(svc.Object, 5, "User").GetAll() as OkObjectResult;

        Assert.Equal(200, result!.StatusCode);
    }

    // ── GET /api/issues/{id} ──────────────────────────────────────────────────

    [Fact]
    public async Task GetById_Found_Returns200()
    {
        var svc = new Mock<IIssueService>();
        svc.Setup(s => s.GetByIdAsync(1)).ReturnsAsync(MakeDto(1));

        var result = await BuildController(svc.Object).GetById(1) as OkObjectResult;

        Assert.Equal(200, result!.StatusCode);
    }

    [Fact]
    public async Task GetById_NotFound_ThrowsNotFoundException()
    {
        var svc = new Mock<IIssueService>();
        svc.Setup(s => s.GetByIdAsync(99)).ThrowsAsync(new NotFoundException("not found"));

        await Assert.ThrowsAsync<NotFoundException>(
            () => BuildController(svc.Object).GetById(99));
    }

    // ── GET /api/issues/status/{status} ──────────────────────────────────────

    [Fact]
    public async Task GetByStatus_ValidStatus_Returns200()
    {
        var svc = new Mock<IIssueService>();
        svc.Setup(s => s.GetByStatusAsync("Open")).ReturnsAsync(new[] { MakeDto() });

        var result = await BuildController(svc.Object).GetByStatus("Open") as OkObjectResult;

        Assert.Equal(200, result!.StatusCode);
    }

    [Fact]
    public async Task GetByStatus_InvalidStatus_ThrowsBadRequestException()
    {
        var svc = new Mock<IIssueService>();
        svc.Setup(s => s.GetByStatusAsync("Bad")).ThrowsAsync(new BadRequestException("invalid"));

        await Assert.ThrowsAsync<BadRequestException>(
            () => BuildController(svc.Object).GetByStatus("Bad"));
    }

    // ── GET /api/issues/assigned/{userId} — Admin only ────────────────────────

    [Fact]
    public async Task GetByAssignedUser_Admin_Returns200()
    {
        var svc = new Mock<IIssueService>();
        svc.Setup(s => s.GetByAssignedUserAsync(5)).ReturnsAsync(new[] { MakeDto() });

        var result = await BuildController(svc.Object, 1, "Admin").GetByAssignedUser(5) as OkObjectResult;

        Assert.Equal(200, result!.StatusCode);
    }

    // ── POST /api/issues ──────────────────────────────────────────────────────

    [Fact]
    public async Task Create_Success_Returns201()
    {
        var svc = new Mock<IIssueService>();
        var dto = new CreateIssueDto("Title", "desc", IssuePriority.Low, null);
        svc.Setup(s => s.CreateAsync(dto, 1)).ReturnsAsync(MakeDto(1));

        var result = await BuildController(svc.Object).Create(dto) as CreatedAtActionResult;

        Assert.Equal(201, result!.StatusCode);
    }

    [Fact]
    public async Task Create_InvalidAssignedUser_ThrowsNotFoundException()
    {
        var svc = new Mock<IIssueService>();
        var dto = new CreateIssueDto("Title", "desc", IssuePriority.Low, 99);
        svc.Setup(s => s.CreateAsync(dto, 1)).ThrowsAsync(new NotFoundException("user not found"));

        await Assert.ThrowsAsync<NotFoundException>(
            () => BuildController(svc.Object).Create(dto));
    }

    // ── PUT /api/issues/{id} ──────────────────────────────────────────────────

    [Fact]
    public async Task Update_ByOwner_Returns200()
    {
        var svc = new Mock<IIssueService>();
        var dto = new UpdateIssueDto("T", "d", IssueStatus.Open, IssuePriority.Low, null);
        svc.Setup(s => s.UpdateAsync(1, dto, 10, "User")).ReturnsAsync(MakeDto());

        var result = await BuildController(svc.Object, 10, "User").Update(1, dto) as OkObjectResult;

        Assert.Equal(200, result!.StatusCode);
    }

    [Fact]
    public async Task Update_ForbiddenUser_ThrowsForbiddenException()
    {
        var svc = new Mock<IIssueService>();
        var dto = new UpdateIssueDto("T", "d", IssueStatus.Open, IssuePriority.Low, null);
        svc.Setup(s => s.UpdateAsync(1, dto, 99, "User")).ThrowsAsync(new ForbiddenException("forbidden"));

        await Assert.ThrowsAsync<ForbiddenException>(
            () => BuildController(svc.Object, 99, "User").Update(1, dto));
    }

    [Fact]
    public async Task Update_NotFound_ThrowsNotFoundException()
    {
        var svc = new Mock<IIssueService>();
        var dto = new UpdateIssueDto("T", "d", IssueStatus.Open, IssuePriority.Low, null);
        svc.Setup(s => s.UpdateAsync(99, dto, 1, "Admin")).ThrowsAsync(new NotFoundException("not found"));

        await Assert.ThrowsAsync<NotFoundException>(
            () => BuildController(svc.Object, 1, "Admin").Update(99, dto));
    }

    // ── DELETE /api/issues/{id} — Admin only ──────────────────────────────────

    [Fact]
    public async Task Delete_Admin_Success_Returns204()
    {
        var svc = new Mock<IIssueService>();
        svc.Setup(s => s.DeleteAsync(1)).Returns(Task.CompletedTask);

        var result = await BuildController(svc.Object, 1, "Admin").Delete(1) as NoContentResult;

        Assert.Equal(204, result!.StatusCode);
    }

    [Fact]
    public async Task Delete_Admin_NotFound_ThrowsNotFoundException()
    {
        var svc = new Mock<IIssueService>();
        svc.Setup(s => s.DeleteAsync(99)).ThrowsAsync(new NotFoundException("not found"));

        await Assert.ThrowsAsync<NotFoundException>(
            () => BuildController(svc.Object, 1, "Admin").Delete(99));
    }

    /// <summary>
    /// The [Authorize(Roles="Admin")] attribute on the Delete action enforces 403 for User role.
    /// This is verified by the presence of the attribute — runtime enforcement is handled by ASP.NET auth middleware.
    /// The service layer would never be called for User role due to the attribute.
    /// </summary>
    [Fact]
    public void Delete_Endpoint_HasAdminRoleAttribute()
    {
        var method = typeof(IssuesController).GetMethod(nameof(IssuesController.Delete));
        var attr   = method!.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), false)
                            .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>()
                            .FirstOrDefault();

        Assert.NotNull(attr);
        Assert.Equal("Admin", attr!.Roles);
    }

    [Fact]
    public void GetByAssignedUser_Endpoint_HasAdminRoleAttribute()
    {
        var method = typeof(IssuesController).GetMethod(nameof(IssuesController.GetByAssignedUser));
        var attr   = method!.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), false)
                            .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>()
                            .FirstOrDefault();

        Assert.NotNull(attr);
        Assert.Equal("Admin", attr!.Roles);
    }
}
