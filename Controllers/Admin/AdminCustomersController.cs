using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using KeervaBotonics.API.Services.Interfaces;
using KeervaBotonics.API.DTOs.Responses;
using KeervaBotonics.API.Data;
using Microsoft.EntityFrameworkCore;

namespace KeervaBotonics.API.Controllers.Admin
{
    [Authorize]
    [ApiController]
    [Route("api/admin/[controller]")]
    public class CustomersController : ControllerBase
    {
        private readonly ICustomerService _customerService;
        private readonly AppDbContext _context;
        private readonly ILogger<CustomersController> _logger;

        public CustomersController(ICustomerService customerService, AppDbContext context, ILogger<CustomersController> logger)
        {
            _customerService = customerService;
            _context = context;
            _logger = logger;
        }

        [HttpGet("summary")]
        public async Task<ActionResult<object>> GetSummary()
        {
            try
            {
                var result = await _customerService.GetCustomerStatsAsync();
                return Ok(DTOs.ApiResponse<object>.SuccessResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching customer summary");
                return StatusCode(500, DTOs.ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [HttpGet]
        public async Task<ActionResult<object>> GetCustomers([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null)
        {
            try
            {
                var result = await _customerService.GetCustomersAsync(page, pageSize, search);
                return Ok(DTOs.ApiResponse<DTOs.PaginatedResponse<CustomerDto>>.SuccessResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching customers");
                return StatusCode(500, DTOs.ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<object>> GetCustomerById([FromRoute] int id)
        {
            try
            {
                var customer = await _customerService.GetCustomerByIdAsync(id);
                if (customer == null)
                    return NotFound(DTOs.ApiResponse<object>.ErrorResponse("Customer not found"));

                var orders = await _context.Orders
                    .Where(o => o.CustomerId == id)
                    .OrderByDescending(o => o.OrderedAt)
                        .Select(o => new DTOs.Responses.OrderSummaryDto
                    {
                        OrderId = o.OrderId,
                        OrderNumber = o.OrderNumber,
                        CustomerName = o.Customer != null ? o.Customer.FullName : string.Empty,
                        PhoneNumber = o.Customer != null ? o.Customer.PhoneNumber : string.Empty,
                        Email = o.Customer != null ? o.Customer.Email : null,
                        TotalAmount = o.TotalAmount,
                        Status = o.Status.ToString(),
                        ItemCount = o.OrderItems.Count,
                        OrderedAt = o.OrderedAt
                    })
                    .ToListAsync();

                var payload = new { customer, orders };
                return Ok(DTOs.ApiResponse<object>.SuccessResponse(payload));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching customer details");
                return StatusCode(500, DTOs.ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }
    }
}
