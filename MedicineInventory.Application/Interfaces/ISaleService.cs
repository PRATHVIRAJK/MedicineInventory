using MedicineInventory.Application.DTOs;

namespace MedicineInventory.Application.Interfaces;

public interface ISaleService
{
    Task RecordSaleAsync(SaleDto saleDto);

    Task<IEnumerable<SaleDto>> GetAllSalesAsync();

    Task<SaleDto?> GetSaleByIdAsync(int id);
}