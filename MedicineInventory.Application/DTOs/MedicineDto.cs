using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace MedicineInventory.Application.DTOs
{
    public class MedicineDto
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string? FullName { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        public DateTime ExpiryDate { get; set; }

        [Range(0, int.MaxValue)]
        public int Quantity { get; set; }

        [Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
        public decimal Price { get; set; }

        [Required]
        [StringLength(100)]
        public string? Brand { get; set; }
    }
}
