using System;
using System.Collections.Generic;
using System.Text;

namespace MedicineInventory.Domain.Entities
{
    public class SaleCreatedEvent
    {
        public int MedicineId { get; set; }
        public int QuantitySold { get; set; }
        public decimal UnitPrice { get; set; }
        public DateTime SaleDate { get; set; }
    }
}
