using AutoMapper;
using MedicineInventory.Mapping;
using Microsoft.Extensions.Logging.Abstractions;

namespace MedicineInventory.Tests
{
    public static class TestMapper
    {
        public static IMapper Create()
        {
            var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance);
            return config.CreateMapper();
        }
    }
}
