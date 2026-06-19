using IssueTracker.API.DTOs;

namespace IssueTracker.API.Services;

public interface IAuthService
{
    Task<UserProfileDto> RegisterAsync(RegisterDto dto);
    Task<LoginResponseDto> LoginAsync(LoginDto dto);
}
