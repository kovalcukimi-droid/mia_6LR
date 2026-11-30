using AutoMapper;
using MIA_API_4LR.DTOs.Auth;
using MIA_API_4LR.DTOs.Bookings;
using MIA_API_4LR.DTOs.Residents;
using MIA_API_4LR.DTOs.Workspaces;
using MIA_API_4LR.Models;

namespace MIA_API_4LR.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {

        CreateMap<Resident, ResidentResponseDto>();
        CreateMap<CreateResidentDto, Resident>();
        CreateMap<UpdateResidentDto, Resident>();

        CreateMap<Workspace, WorkspaceResponseDto>();
        CreateMap<CreateWorkspaceDto, Workspace>();
        CreateMap<UpdateWorkspaceDto, Workspace>();

        CreateMap<CreateBookingDto, Booking>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Status, o => o.Ignore())
            .ForMember(d => d.FinalPrice, o => o.Ignore())
            .ForMember(d => d.RefundAmount, o => o.Ignore())
            .ForMember(d => d.CreatedAt, o => o.Ignore())
            .ForMember(d => d.PaymentDeadline, o => o.Ignore())
            .ForMember(d => d.ConfirmedAt, o => o.Ignore())
            .ForMember(d => d.CancelledAt, o => o.Ignore());

        CreateMap<Booking, BookingResponseDto>()
            .ForMember(d => d.EndTime, o => o.MapFrom(s => s.StartTime.AddMinutes(s.DurationMinutes)));

        CreateMap<User, AuthResponseDto>()
            .ForMember(d => d.Role, o => o.MapFrom(s => s.Role.ToString()))
            .ForMember(d => d.AccessToken, o => o.Ignore())
            .ForMember(d => d.RefreshToken, o => o.Ignore())
            .ForMember(d => d.AccessTokenExpiresAt, o => o.Ignore())
            .ForMember(d => d.RefreshTokenExpiresAt, o => o.Ignore());
    }
}
