using System.ComponentModel.DataAnnotations;
using IssueTracker.API.Models;

namespace IssueTracker.API.DTOs;

public record CreateIssueDto(
    [Required, StringLength(300, MinimumLength = 1)] string Title,
    string Description,
    [Required] IssuePriority Priority,
    int? AssignedUserId
);
