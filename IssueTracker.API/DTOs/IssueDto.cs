using IssueTracker.API.Models;

namespace IssueTracker.API.DTOs;

public record IssueDto(
    int Id,
    string Title,
    string Description,
    IssueStatus Status,
    IssuePriority Priority,
    int? AssignedUserId,
    string? AssignedUsername,
    int CreatedByUserId,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
