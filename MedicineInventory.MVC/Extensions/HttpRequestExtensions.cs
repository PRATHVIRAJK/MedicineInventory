namespace MedicineInventory.MVC.Extensions
{
    public static class HttpRequestExtensions
    {
        public static bool IsFetchRequest(this HttpRequest request) =>
            request.Headers["X-Requested-With"] == "fetch";
    }
}
