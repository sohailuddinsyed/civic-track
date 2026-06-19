using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AutoMapper;
using IssueTracker.API.DTOs;
using IssueTracker.API.Exceptions;
using IssueTracker.API.Models;
using IssueTracker.API.Repositories;
using Microsoft.IdentityModel.Tokens;

namespace IssueTracker.API.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IMapper _mapper;
    private readonly IConfiguration _config;

    public AuthService(IUserRepository users, IMapper mapper, IConfiguration config)
    {
        _users = users;
        _mapper = mapper;
        _config = config;
    }

    public async Task<UserProfileDto> RegisterAsync(RegisterDto dto)
    {
        var existing = await _users.GetByEmailAsync(dto.Email);
        if (existing is not null)
            throw new ConflictException($"Email '{dto.Email}' is already registered.");

        var user = new User
        {
            Username    = dto.Username,
            Email       = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role        = "User",
            CreatedAt   = DateTime.UtcNow
        };

        await _users.AddAsync(user);
        return _mapper.Map<UserProfileDto>(user);
    }

    public async Task<LoginResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _users.GetByEmailAsync(dto.Email)
            ?? throw new UnauthorizedException("Invalid email or password.");

        if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid email or password.");

        var token = GenerateToken(user);
        return new LoginResponseDto(token, user.Role);
    }

    private string GenerateToken(User user)
    {
        var key     = _config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key missing.");
        var issuer  = _config["Jwt:Issuer"];
        var audience = _config["Jwt:Audience"];
        var expMinutes = int.Parse(_config["Jwt:ExpirationMinutes"] ?? "60");

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var creds      = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer:   issuer,
            audience: audience,
            claims:   claims,
            expires:  DateTime.UtcNow.AddMinutes(expMinutes),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
