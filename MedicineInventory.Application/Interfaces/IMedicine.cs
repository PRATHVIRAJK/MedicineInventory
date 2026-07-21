using MedicineInventory.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Text;

namespace MedicineInventory.Application.Interfaces
{
    public interface IMedicineService
    {

        public Task<List<MedicineDto>> GetAllAsync();

        public Task<MedicineDto?> GetByIdAsync(int id);

        public Task AddAsync(MedicineDto medicine);

        public Task UpdateAsync(MedicineDto medicine, int id);

        public Task DeleteAsync(int id);
    }
}
