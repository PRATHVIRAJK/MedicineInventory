namespace MedicineInventory.Infrastructure.Persistence
{
    public enum DataFile
    {
        Medicines,
        Sales
    }

    public static class DataFileExtensions
    {
        private static readonly Dictionary<DataFile, string> FileNames = new()
        {
            { DataFile.Medicines, "medicines.json" },
            { DataFile.Sales, "sales.json" }
        };

        public static string ToFileName(this DataFile file)
        {
            return FileNames[file];
        }
    }
}
