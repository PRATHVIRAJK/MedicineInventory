using MedicineInventory.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace MedicineInventory.Domain.Interfaces
{
    public interface ISaleRepository
    {
        Task<List<Sales>> GetAllAsync();

        Task AddAsync(Sales sale);

        Task<Sales?> GetAllByIdAsync(int id);
    }
}
