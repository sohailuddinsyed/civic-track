using IssueTracker.API.Models;

namespace IssueTracker.API.Repositories;

public interface IIssueRepository
{
    Task<Issue?> GetByIdAsync(int id);
    Task<IEnumerable<Issue>> GetAllAsync();
    Task<IEnumerable<Issue>> GetByStatusAsync(IssueStatus status);
    Task<IEnumerable<Issue>> GetByAssignedUserAsync(int userId);
    Task<Issue> AddAsync(Issue issue);
    Task UpdateAsync(Issue issue);
    Task DeleteAsync(int id);
    Task<bool> ExistsAsync(int id);
}
