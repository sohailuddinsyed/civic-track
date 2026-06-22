using System.ComponentModel.DataAnnotations;

namespace IssueTracker.API.DTOs;

public record UpdateUserDto(
    [Required] string Username,
    [Required][EmailAddress] string Email,
    [Required] string Role
);
