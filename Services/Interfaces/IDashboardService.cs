using KeervaBotonics.API.DTOs.Responses;
using KeervaBotonics.API.Models;

namespace KeervaBotonics.API.Services.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardStatsDto> GetStatsAsync();
        Task<List<OrderByStatusDto>> GetOrdersByStatusAsync();
        Task<List<TopProductDto>> GetTopProductsAsync(int limit = 5);
        Task<List<OrderSummaryDto>> GetRecentOrdersAsync(int limit = 10);
    }
}
