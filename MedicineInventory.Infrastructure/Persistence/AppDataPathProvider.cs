using Microsoft.Extensions.Hosting;

namespace MedicineInventory.Infrastructure.Persistence
{
    public static class AppDataPathProvider
    {
        private const string DataDirectoryName = "App_Data";

        public static string Resolve(IHostEnvironment env, DataFile file)
        {
            var directory = Path.Combine(env.ContentRootPath, DataDirectoryName);
            Directory.CreateDirectory(directory);
            return Path.Combine(directory, file.ToFileName());
        }
    }
}
