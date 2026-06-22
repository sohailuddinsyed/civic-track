using IssueTracker.API.DTOs;

namespace IssueTracker.API.Services;

public interface IUserService
{
    Task<IEnumerable<UserProfileDto>> GetAllAsync();
    Task<UserProfileDto> GetByIdAsync(int id);
    Task<UserProfileDto> UpdateAsync(int id, UpdateUserDto dto);
    Task DeleteAsync(int id);
}
