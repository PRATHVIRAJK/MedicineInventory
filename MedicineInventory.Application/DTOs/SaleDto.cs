using System.ComponentModel.DataAnnotations;

namespace MedicineInventory.Application.DTOs;

public class SaleDto
{
    [Range(1, int.MaxValue)]
    public int MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int QuantitySold { get; set; }

    [Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    public decimal UnitPrice { get; set; }

    public decimal TotalAmount { get; set; }

    public DateTime SaleDate { get; set; }
}
