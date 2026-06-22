using AutoMapper;
using IssueTracker.API.DTOs;
using IssueTracker.API.Exceptions;
using IssueTracker.API.Repositories;

namespace IssueTracker.API.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _users;
    private readonly IMapper _mapper;

    public UserService(IUserRepository users, IMapper mapper)
    {
        _users  = users;
        _mapper = mapper;
    }

    public async Task<IEnumerable<UserProfileDto>> GetAllAsync()
    {
        var users = await _users.GetAllAsync();
        return _mapper.Map<IEnumerable<UserProfileDto>>(users);
    }

    public async Task<UserProfileDto> GetByIdAsync(int id)
    {
        var user = await _users.GetByIdAsync(id)
            ?? throw new NotFoundException($"User {id} not found.");

        return _mapper.Map<UserProfileDto>(user);
    }

    public async Task<UserProfileDto> UpdateAsync(int id, UpdateUserDto dto)
    {
        var user = await _users.GetByIdAsync(id)
            ?? throw new NotFoundException($"User {id} not found.");

        user.Username = dto.Username;
        user.Email    = dto.Email;
        user.Role     = dto.Role;

        await _users.UpdateAsync(user);
        return _mapper.Map<UserProfileDto>(user);
    }

    public async Task DeleteAsync(int id)
    {
        var exists = await _users.ExistsAsync(id);
        if (!exists)
            throw new NotFoundException($"User {id} not found.");

        await _users.DeleteAsync(id);
    }
}
