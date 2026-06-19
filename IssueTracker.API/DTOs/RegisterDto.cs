using System.ComponentModel.DataAnnotations;

namespace IssueTracker.API.DTOs;

public record RegisterDto(
    [Required, StringLength(100, MinimumLength = 2)] string Username,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password
);
