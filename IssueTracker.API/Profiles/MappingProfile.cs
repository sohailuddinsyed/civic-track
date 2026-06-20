using AutoMapper;
using IssueTracker.API.DTOs;
using IssueTracker.API.Models;

namespace IssueTracker.API.Profiles;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<User, UserProfileDto>();

        CreateMap<Issue, IssueDto>()
            .ConstructUsing((src, ctx) => new IssueDto(
                src.Id,
                src.Title,
                src.Description,
                src.Status,
                src.Priority,
                src.AssignedUserId,
                src.AssignedUser != null ? src.AssignedUser.Username : null,
                src.CreatedByUserId,
                src.CreatedAt,
                src.UpdatedAt
            ))
            .ForAllMembers(opt => opt.Ignore());
    }
}
