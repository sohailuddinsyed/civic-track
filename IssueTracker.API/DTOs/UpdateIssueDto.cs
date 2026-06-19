using System.ComponentModel.DataAnnotations;
using IssueTracker.API.Models;

namespace IssueTracker.API.DTOs;

public record UpdateIssueDto(
    [Required, StringLength(300, MinimumLength = 1)] string Title,
    string Description,
    [Required] IssueStatus Status,
    [Required] IssuePriority Priority,
    int? AssignedUserId
);
