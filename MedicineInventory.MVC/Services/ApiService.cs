using MedicineInventory.MVC.Models;

namespace MedicineInventory.MVC.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ApiService> _logger;

        public ApiService(HttpClient httpClient, ILogger<ApiService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<List<MedicineViewModel>> GetMedicinesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<MedicineViewModel>>(
                    "api/medicines", cancellationToken);
                return result ?? new List<MedicineViewModel>();
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Failed to fetch medicines from API");
                throw;
            }
        }

        public async Task<List<MedicineViewModel>> SearchMedicinesAsync(string name, CancellationToken cancellationToken = default)
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<MedicineViewModel>>(
                    $"api/medicines/search?name={Uri.EscapeDataString(name)}", cancellationToken);
                return result ?? new List<MedicineViewModel>();
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Failed to search medicines for {Name}", name);
                throw;
            }
        }

        public Task<bool> AddMedicineAsync(MedicineViewModel model, CancellationToken cancellationToken = default) =>
            SendAsync(() => _httpClient.PostAsJsonAsync("api/medicines", model, cancellationToken), $"add medicine {model?.FullName}");

        public async Task<MedicineViewModel?> GetMedicineByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<MedicineViewModel>($"api/medicines/{id}", cancellationToken);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Failed to fetch medicine {Id}", id);
                return null;
            }
        }

        public Task<bool> UpdateMedicineAsync(int id, MedicineViewModel model, CancellationToken cancellationToken = default) =>
            SendAsync(() => _httpClient.PutAsJsonAsync($"api/medicines/{id}", model, cancellationToken), $"update medicine {id}");

        public Task<bool> DeleteMedicineAsync(int id, CancellationToken cancellationToken = default) =>
            SendAsync(() => _httpClient.DeleteAsync($"api/medicines/{id}", cancellationToken), $"delete medicine {id}");

        private async Task<bool> SendAsync(Func<Task<HttpResponseMessage>> send, string action)
        {
            try
            {
                var response = await send();
                response.EnsureSuccessStatusCode();
                return true;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Failed to {Action}", action);
                return false;
            }
        }

        public async Task<List<SaleViewModel>> GetSalesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<SaleViewModel>>(
                    "api/sales", cancellationToken);
                return result ?? new List<SaleViewModel>();
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Failed to fetch sales from API");
                throw;
            }
        }

        public async Task<(bool Success, string? ErrorMessage)> RecordSaleAsync(SaleViewModel model, CancellationToken cancellationToken = default)
        {
            var response = await _httpClient.PostAsJsonAsync("api/sales", model, cancellationToken);

            if (response.IsSuccessStatusCode)
                return (true, null);

            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("RecordSale failed: {Status} - {Error}", response.StatusCode, error);
            return (false, error);
        }
    }
}
