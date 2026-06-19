using System.ComponentModel.DataAnnotations;

namespace IssueTracker.API.DTOs;

public record LoginDto(
    [Required, EmailAddress] string Email,
    [Required] string Password
);
