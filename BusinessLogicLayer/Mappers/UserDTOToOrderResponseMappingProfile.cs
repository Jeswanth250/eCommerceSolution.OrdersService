using AutoMapper;
using eCommerce.OrderMicroservice.BusinessLogicLayer.DTO;

namespace eCommerce.OrderMicroservice.BusinessLogicLayer.Mappers;

public class UserDTOToOrderResponseMappingProfile:Profile
{
    public UserDTOToOrderResponseMappingProfile()
    {
        CreateMap<UserDTO, OrderResponse>()
            .ForMember(dest => dest.UserPersonName, opt => opt.MapFrom(src => src.PersonName))
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email));
    }
}