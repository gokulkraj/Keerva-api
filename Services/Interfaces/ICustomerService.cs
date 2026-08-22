using KeervaBotonics.API.DTOs.Responses;

namespace KeervaBotonics.API.Services.Interfaces
{
    public interface ICustomerService
    {
        Task<DTOs.PaginatedResponse<CustomerDto>> GetCustomersAsync(int page = 1, int pageSize = 20, string? search = null);
        Task<CustomerDto?> GetCustomerByIdAsync(int id);
        Task<object> GetCustomerStatsAsync();
    }
}
