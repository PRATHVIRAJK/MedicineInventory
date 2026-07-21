using System;
using System.Collections.Generic;
using System.Text;

namespace MedicineInventory.Domain.Entities
{
    public class Sales
    {
        public int Id { get; set; }
        public int MedicineId { get; set; }
        public int QuantitySold { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime SaleDate { get; set; } 
    }
}
