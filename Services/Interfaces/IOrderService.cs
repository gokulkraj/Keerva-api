using KeervaBotonics.API.DTOs;
using KeervaBotonics.API.DTOs.Responses;
using KeervaBotonics.API.Models;

namespace KeervaBotonics.API.Services.Interfaces
{
    public interface IOrderService
    {
        Task<OrderDto> PlaceOrderAsync(KeervaBotonics.API.DTOs.Requests.PlaceOrderRequest request);
        Task<OrderDto?> CreateOrderFromWebhookAsync(string razorpayOrderId, string razorpayPaymentId, Dictionary<string, string> notes);
        Task<PaginatedResponse<OrderSummaryDto>> GetOrdersAsync(int page = 1, int pageSize = 20, string? status = null, DateTime? fromDate = null, DateTime? toDate = null, string? search = null);
        Task<object> GetOrderSummaryAsync();
        Task<OrderDto?> GetOrderByIdAsync(int id);
        Task<OrderDto> UpdateOrderStatusAsync(int id, KeervaBotonics.API.DTOs.Requests.UpdateOrderStatusRequest request, int? adminUserId, string? adminName);
        
    }
}
