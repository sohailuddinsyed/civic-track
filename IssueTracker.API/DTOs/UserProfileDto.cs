namespace IssueTracker.API.DTOs;

public record UserProfileDto(int Id, string Username, string Email, string Role, DateTime CreatedAt);
