using Microsoft.EntityFrameworkCore;
using KeervaBotonics.API.Data;
using KeervaBotonics.API.DTOs.Responses;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Services
{
    public class CustomerService : ICustomerService
    {
        private readonly AppDbContext _context;

        public CustomerService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<DTOs.PaginatedResponse<CustomerDto>> GetCustomersAsync(int page = 1, int pageSize = 20, string? search = null)
        {
            var query = _context.Customers.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(c => c.FullName.Contains(s) || c.PhoneNumber.Contains(s) || (c.Email != null && c.Email.Contains(s)));
            }

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(c => c.UpdatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new CustomerDto
                {
                    CustomerId = c.CustomerId,
                    FullName = c.FullName,
                    PhoneNumber = c.PhoneNumber,
                    Email = c.Email,
                    TotalOrders = _context.Orders.Count(o => o.CustomerId == c.CustomerId),
                    LastOrderDate = _context.Orders.Where(o => o.CustomerId == c.CustomerId).OrderByDescending(o => o.OrderedAt).Select(o => (DateTime?)o.OrderedAt).FirstOrDefault()
                })
                .ToListAsync();

            return new DTOs.PaginatedResponse<CustomerDto>
            {
                Items = items,
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(total / (double)pageSize)
            };
        }

        public async Task<object> GetCustomerStatsAsync()
        {
            var totalCustomers = await _context.Customers.CountAsync();
            var withOrders = await _context.Customers.CountAsync(c => _context.Orders.Any(o => o.CustomerId == c.CustomerId));
            var withEmail = await _context.Customers.CountAsync(c => c.Email != null && c.Email != "");

            return new
            {
                totalCustomers,
                withOrders,
                withEmail
            };
        }

        public async Task<CustomerDto?> GetCustomerByIdAsync(int id)
        {
            var c = await _context.Customers.FindAsync(id);
            if (c == null) return null;

            var dto = new CustomerDto
            {
                CustomerId = c.CustomerId,
                FullName = c.FullName,
                PhoneNumber = c.PhoneNumber,
                Email = c.Email,
                TotalOrders = await _context.Orders.CountAsync(o => o.CustomerId == c.CustomerId),
                LastOrderDate = await _context.Orders.Where(o => o.CustomerId == c.CustomerId).OrderByDescending(o => o.OrderedAt).Select(o => (DateTime?)o.OrderedAt).FirstOrDefaultAsync()
            };

            return dto;
        }
    }
}
