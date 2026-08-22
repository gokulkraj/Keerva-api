using Microsoft.EntityFrameworkCore;
using KeervaBotonics.API.Data;
using KeervaBotonics.API.Models;
using KeervaBotonics.API.DTOs.Responses;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly AppDbContext _context;

        public DashboardService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardStatsDto> GetStatsAsync()
        {
            var today = DateTime.UtcNow.Date;

            return new DashboardStatsDto
            {
                TotalOrders = await _context.Orders.CountAsync(),
                OrdersToday = await _context.Orders.CountAsync(o => o.OrderedAt.Date == today),
                TotalRevenue = await _context.Orders
                    .Where(o => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Returned)
                    .Where(o => o.PaymentMethod != PaymentMethod.Razorpay || o.PaymentStatus == PaymentStatus.Paid)
                    .SumAsync(o => (decimal?)o.TotalAmount) ?? 0,
                ActiveProducts = await _context.Products.CountAsync(p => p.IsActive && !p.IsDeleted),
                TotalCustomers = await _context.Customers.CountAsync(),
                PendingOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.New || o.Status == OrderStatus.Confirmed)
            };
        }

        public async Task<List<OrderByStatusDto>> GetOrdersByStatusAsync()
        {
            var ordersByStatus = await _context.Orders
                .GroupBy(o => o.Status)
                .Select(g => new OrderByStatusDto
                {
                    Status = g.Key.ToString(),
                    Count = g.Count()
                })
                .ToListAsync();

            return ordersByStatus;
        }

        public async Task<List<TopProductDto>> GetTopProductsAsync(int limit = 5)
        {
            var topProducts = await _context.OrderItems
                .GroupBy(oi => new { oi.ProductId, oi.ProductNameSnapshot })
                .Select(g => new TopProductDto
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.ProductNameSnapshot,
                    TotalQuantity = g.Sum(oi => oi.Quantity),
                    TotalRevenue = g.Sum(oi => oi.LineTotal)
                })
                .OrderByDescending(p => p.TotalQuantity)
                .Take(limit)
                .ToListAsync();

            return topProducts;
        }

        public async Task<List<OrderSummaryDto>> GetRecentOrdersAsync(int limit = 10)
        {
            var recentOrders = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                .OrderByDescending(o => o.OrderedAt)
                .Take(limit)
                .Select(o => new OrderSummaryDto
                {
                    OrderId = o.OrderId,
                    OrderNumber = o.OrderNumber,
                    CustomerName = o.Customer!.FullName,
                    PhoneNumber = o.Customer.PhoneNumber,
                    Email = o.Customer.Email,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status.ToString(),
                    ItemCount = o.OrderItems.Count,
                    OrderedAt = o.OrderedAt
                })
                .ToListAsync();

            return recentOrders;
        }
    }
}
