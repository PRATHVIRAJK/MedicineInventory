

using MedicineInventory.Domain.Entities;

namespace MedicineInventory.Application.Interfaces
{
    public interface IMedicineRepository
    {
        Task<List<Medicine>> GetAllAsync();

        Task<Medicine?> GetByIdAsync(int id);

        Task AddAsync(Medicine medicine);

        Task UpdateAsync(Medicine medicine);

        Task DeleteAsync(int id);


    }
}
