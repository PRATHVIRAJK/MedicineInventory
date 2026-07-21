using MedicineInventory.Domain.Entities;

namespace MedicineInventory.Domain.Interfaces
{
    public interface IKafkaProducer
    {
        Task PublishSaleCreatedAsync(SaleCreatedEvent saleEvent);
    }
}
