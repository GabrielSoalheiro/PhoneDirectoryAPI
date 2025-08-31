using AutoMapper;
using PhoneDirectoryAPI.DTOs;
using PhoneDirectoryAPI.Models;

namespace PhoneDirectoryAPI.Mappings
{
    public class ContactMappingProfile : Profile
    {
        public ContactMappingProfile()
        {
            // Contact mappings
            CreateMap<Contact, ContactDto>();
            CreateMap<ContactDto, Contact>();

            CreateMap<CreateContactDto, Contact>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.CriadoEm, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.AtualizadoEm, opt => opt.MapFrom(src => DateTime.UtcNow));

            CreateMap<UpdateContactDto, Contact>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.CriadoEm, opt => opt.Ignore())
                .ForMember(dest => dest.AtualizadoEm, opt => opt.MapFrom(src => DateTime.UtcNow));

            // Address mappings
            CreateMap<Address, AddressDto>();
            CreateMap<AddressDto, Address>();

            CreateMap<CreateAddressDto, Address>()
                .ForMember(dest => dest.Pais, opt => opt.MapFrom(src => "Brasil"));
        }
    }
}