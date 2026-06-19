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
            .ForMember(dest => dest.AssignedUsername,
                opt => opt.MapFrom(src => src.AssignedUser != null ? src.AssignedUser.Username : null));
    }
}
