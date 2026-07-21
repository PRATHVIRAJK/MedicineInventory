using AutoMapper;
using MedicineInventory.Application.DTOs;
using MedicineInventory.Domain.Entities;

namespace MedicineInventory.Mapping
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<Medicine, MedicineDto>().ReverseMap();
            CreateMap<Sales, SaleDto>().ReverseMap();
            CreateMap<SaleDto, SaleCreatedEvent>();
        }
    }
}
