using AutoMapper;
using IssueTracker.API.DTOs;
using IssueTracker.API.Exceptions;
using IssueTracker.API.Models;
using IssueTracker.API.Repositories;

namespace IssueTracker.API.Services;

public class IssueService : IIssueService
{
    private readonly IIssueRepository _issues;
    private readonly IUserRepository _users;
    private readonly IMapper _mapper;

    public IssueService(IIssueRepository issues, IUserRepository users, IMapper mapper)
    {
        _issues = issues;
        _users  = users;
        _mapper = mapper;
    }

    public async Task<IEnumerable<IssueDto>> GetIssuesAsync(int userId, string role)
    {
        var issues = role == "Admin"
            ? await _issues.GetAllAsync()
            : await _issues.GetByAssignedUserAsync(userId);

        return _mapper.Map<IEnumerable<IssueDto>>(issues);
    }

    public async Task<IssueDto> GetByIdAsync(int id)
    {
        var issue = await _issues.GetByIdAsync(id)
            ?? throw new NotFoundException($"Issue {id} not found.");

        return _mapper.Map<IssueDto>(issue);
    }

    public async Task<IssueDto> CreateAsync(CreateIssueDto dto, int createdByUserId)
    {
        if (dto.AssignedUserId.HasValue)
        {
            var assignee = await _users.ExistsAsync(dto.AssignedUserId.Value);
            if (!assignee)
                throw new NotFoundException($"User {dto.AssignedUserId.Value} not found.");
        }

        var now = DateTime.UtcNow;
        var issue = new Issue
        {
            Title           = dto.Title,
            Description     = dto.Description,
            Priority        = dto.Priority,
            AssignedUserId  = dto.AssignedUserId,
            Status          = IssueStatus.Open,
            CreatedByUserId = createdByUserId,
            CreatedAt       = now,
            UpdatedAt       = now
        };

        var created = await _issues.AddAsync(issue);
        var reloaded = await _issues.GetByIdAsync(created.Id);
        return _mapper.Map<IssueDto>(reloaded);
    }

    public async Task<IssueDto> UpdateAsync(int id, UpdateIssueDto dto, int requestingUserId, string role)
    {
        var issue = await _issues.GetByIdAsync(id)
            ?? throw new NotFoundException($"Issue {id} not found.");

        if (role != "Admin" && issue.CreatedByUserId != requestingUserId)
            throw new ForbiddenException("You are not allowed to update this issue.");

        issue.Title          = dto.Title;
        issue.Description    = dto.Description;
        issue.Status         = dto.Status;
        issue.Priority       = dto.Priority;
        issue.AssignedUserId = dto.AssignedUserId;
        issue.UpdatedAt      = DateTime.UtcNow;

        await _issues.UpdateAsync(issue);

        var reloaded = await _issues.GetByIdAsync(id);
        return _mapper.Map<IssueDto>(reloaded);
    }

    public async Task DeleteAsync(int id)
    {
        var exists = await _issues.ExistsAsync(id);
        if (!exists)
            throw new NotFoundException($"Issue {id} not found.");

        await _issues.DeleteAsync(id);
    }

    public async Task<IEnumerable<IssueDto>> GetByStatusAsync(string status)
    {
        if (!Enum.TryParse<IssueStatus>(status, ignoreCase: true, out var parsed))
            throw new BadRequestException($"Invalid status value: '{status}'.");

        var issues = await _issues.GetByStatusAsync(parsed);
        return _mapper.Map<IEnumerable<IssueDto>>(issues);
    }

    public async Task<IEnumerable<IssueDto>> GetByAssignedUserAsync(int userId)
    {
        var issues = await _issues.GetByAssignedUserAsync(userId);
        return _mapper.Map<IEnumerable<IssueDto>>(issues);
    }
}
