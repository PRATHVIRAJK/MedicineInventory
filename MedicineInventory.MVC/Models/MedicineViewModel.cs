namespace MedicineInventory.MVC.Models
{
    public class MedicineViewModel
    {
        public int Id { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string Notes { get; set; } = string.Empty;

        public DateTime ExpiryDate { get; set; }

        public int Quantity { get; set; }

        public decimal Price { get; set; }

        public string Brand { get; set; } = string.Empty;

        public bool IsExpiringSoon =>
            ExpiryDate <= DateTime.Today.AddDays(30);

        public bool IsLowStock =>
            Quantity < 10;
    }
}
