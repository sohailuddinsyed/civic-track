using IssueTracker.API.Data;
using IssueTracker.API.Models;
using Microsoft.EntityFrameworkCore;

namespace IssueTracker.API.Repositories;

public class IssueRepository : IIssueRepository
{
    private readonly AppDbContext _db;

    public IssueRepository(AppDbContext db) => _db = db;

    public async Task<Issue?> GetByIdAsync(int id) =>
        await _db.Issues
            .Include(i => i.AssignedUser)
            .Include(i => i.CreatedByUser)
            .FirstOrDefaultAsync(i => i.Id == id);

    public async Task<IEnumerable<Issue>> GetAllAsync() =>
        await _db.Issues
            .Include(i => i.AssignedUser)
            .Include(i => i.CreatedByUser)
            .ToListAsync();

    public async Task<IEnumerable<Issue>> GetByStatusAsync(IssueStatus status) =>
        await _db.Issues
            .Include(i => i.AssignedUser)
            .Include(i => i.CreatedByUser)
            .Where(i => i.Status == status)
            .ToListAsync();

    public async Task<IEnumerable<Issue>> GetByAssignedUserAsync(int userId) =>
        await _db.Issues
            .Include(i => i.AssignedUser)
            .Include(i => i.CreatedByUser)
            .Where(i => i.AssignedUserId == userId)
            .ToListAsync();

    public async Task<Issue> AddAsync(Issue issue)
    {
        _db.Issues.Add(issue);
        await _db.SaveChangesAsync();
        return issue;
    }

    public async Task UpdateAsync(Issue issue)
    {
        _db.Issues.Update(issue);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var issue = await _db.Issues.FindAsync(id);
        if (issue is not null)
        {
            _db.Issues.Remove(issue);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(int id) =>
        await _db.Issues.AnyAsync(i => i.Id == id);
}
