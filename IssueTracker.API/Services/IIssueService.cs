using IssueTracker.API.DTOs;

namespace IssueTracker.API.Services;

public interface IIssueService
{
    Task<IEnumerable<IssueDto>> GetIssuesAsync(int userId, string role);
    Task<IssueDto> GetByIdAsync(int id);
    Task<IssueDto> CreateAsync(CreateIssueDto dto, int createdByUserId);
    Task<IssueDto> UpdateAsync(int id, UpdateIssueDto dto, int requestingUserId, string role);
    Task DeleteAsync(int id);
    Task<IEnumerable<IssueDto>> GetByStatusAsync(string status);
    Task<IEnumerable<IssueDto>> GetByAssignedUserAsync(int userId);
}
