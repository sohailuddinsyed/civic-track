using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AutoMapper;
using IssueTracker.API.DTOs;
using IssueTracker.API.Exceptions;
using IssueTracker.API.Models;
using IssueTracker.API.Profiles;
using IssueTracker.API.Repositories;
using IssueTracker.API.Services;
using Microsoft.Extensions.Configuration;
using Moq;

namespace IssueTracker.Tests.Auth;

public class AuthServiceTests
{
    // ── Helpers ──────────────────────────────────────────────────────────────

    private static IConfiguration BuildConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"]               = "test-secret-key-that-is-long-enough-32ch",
                ["Jwt:Issuer"]            = "TestIssuer",
                ["Jwt:Audience"]          = "TestAudience",
                ["Jwt:ExpirationMinutes"] = "60"
            })
            .Build();

    private static IMapper BuildMapper()
    {
        var cfg = new MapperConfiguration(c => c.AddProfile<MappingProfile>());
        return cfg.CreateMapper();
    }

    private static AuthService BuildService(IUserRepository repo) =>
        new(repo, BuildMapper(), BuildConfig());

    // ── RegisterAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task RegisterAsync_ValidDto_ReturnsUserProfileDto()
    {
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((User?)null);
        mock.Setup(r => r.AddAsync(It.IsAny<User>()))
            .ReturnsAsync((User u) => { u.Id = 1; return u; });

        var sut = BuildService(mock.Object);
        var dto = new RegisterDto("alice", "alice@example.com", "password123");

        var result = await sut.RegisterAsync(dto);

        Assert.Equal("alice", result.Username);
        Assert.Equal("alice@example.com", result.Email);
        Assert.Equal("User", result.Role);
    }

    [Fact]
    public async Task RegisterAsync_PasswordIsHashed_NotPlaintext()
    {
        User? saved = null;
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((User?)null);
        mock.Setup(r => r.AddAsync(It.IsAny<User>()))
            .Callback<User>(u => saved = u)
            .ReturnsAsync((User u) => u);

        var sut = BuildService(mock.Object);
        await sut.RegisterAsync(new RegisterDto("bob", "bob@example.com", "secret"));

        Assert.NotNull(saved);
        Assert.NotEqual("secret", saved!.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("secret", saved.PasswordHash));
    }

    [Fact]
    public async Task RegisterAsync_DefaultRoleIsUser()
    {
        User? saved = null;
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((User?)null);
        mock.Setup(r => r.AddAsync(It.IsAny<User>()))
            .Callback<User>(u => saved = u)
            .ReturnsAsync((User u) => u);

        await BuildService(mock.Object)
            .RegisterAsync(new RegisterDto("carol", "carol@example.com", "pass123"));

        Assert.Equal("User", saved!.Role);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ThrowsConflictException()
    {
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.GetByEmailAsync("dup@example.com"))
            .ReturnsAsync(new User { Email = "dup@example.com" });

        var sut = BuildService(mock.Object);

        await Assert.ThrowsAsync<ConflictException>(
            () => sut.RegisterAsync(new RegisterDto("dave", "dup@example.com", "pass123")));
    }

    // ── LoginAsync ────────────────────────────────────────────────────────────

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsTokenAndRole()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("correct");
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.GetByEmailAsync("eve@example.com"))
            .ReturnsAsync(new User { Id = 5, Email = "eve@example.com", PasswordHash = hash, Role = "Admin" });

        var result = await BuildService(mock.Object)
            .LoginAsync(new LoginDto("eve@example.com", "correct"));

        Assert.False(string.IsNullOrWhiteSpace(result.Token));
        Assert.Equal("Admin", result.Role);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsUnauthorizedException()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("correct");
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.GetByEmailAsync("frank@example.com"))
            .ReturnsAsync(new User { Email = "frank@example.com", PasswordHash = hash, Role = "User" });

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => BuildService(mock.Object).LoginAsync(new LoginDto("frank@example.com", "wrong")));
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ThrowsUnauthorizedException()
    {
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => BuildService(mock.Object).LoginAsync(new LoginDto("nobody@example.com", "pass")));
    }

    // ── JWT claims ────────────────────────────────────────────────────────────

    [Fact]
    public async Task LoginAsync_Token_ContainsIdAndRoleClaims()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("pass");
        var mock = new Mock<IUserRepository>();
        mock.Setup(r => r.GetByEmailAsync("grace@example.com"))
            .ReturnsAsync(new User { Id = 42, Email = "grace@example.com", PasswordHash = hash, Role = "User" });

        var result = await BuildService(mock.Object)
            .LoginAsync(new LoginDto("grace@example.com", "pass"));

        var handler  = new JwtSecurityTokenHandler();
        var parsed   = handler.ReadJwtToken(result.Token);

        var sub  = parsed.Claims.First(c => c.Type == JwtRegisteredClaimNames.Sub).Value;
        var role = parsed.Claims.First(c =>
            c.Type == ClaimTypes.Role || c.Type == "role").Value;

        Assert.Equal("42", sub);
        Assert.Equal("User", role);
    }
}
