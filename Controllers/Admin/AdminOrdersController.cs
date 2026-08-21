using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using KeervaBotonics.API.Services.Interfaces;
using KeervaBotonics.API.DTOs.Requests;
using KeervaBotonics.API.DTOs.Responses;

namespace KeervaBotonics.API.Controllers.Admin
{
    [Authorize]
    [ApiController]
    [Route("api/admin/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(IOrderService orderService, ILogger<OrdersController> logger)
        {
            _orderService = orderService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<object>> GetOrders(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? status = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null,
            [FromQuery] string? search = null)
        {
            try
            {
                var result = await _orderService.GetOrdersAsync(page, pageSize, status, fromDate, toDate, search);
                return Ok(DTOs.ApiResponse<DTOs.PaginatedResponse<OrderSummaryDto>>.SuccessResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching admin orders");
                return StatusCode(500, DTOs.ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [HttpGet("summary")]
        public async Task<ActionResult<object>> GetOrderSummary()
        {
            try
            {
                var result = await _orderService.GetOrderSummaryAsync();
                return Ok(DTOs.ApiResponse<object>.SuccessResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching order summary");
                return StatusCode(500, DTOs.ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<object>> GetOrderById([FromRoute] int id)
        {
            try
            {
                var order = await _orderService.GetOrderByIdAsync(id);
                if (order == null)
                    return NotFound(DTOs.ApiResponse<object>.ErrorResponse("Order not found"));

                return Ok(DTOs.ApiResponse<OrderDto>.SuccessResponse(order));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching order details");
                return StatusCode(500, DTOs.ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [HttpPatch("{id}/status")]
        public async Task<ActionResult<object>> UpdateOrderStatus([FromRoute] int id, [FromBody] UpdateOrderStatusRequest request)
        {
            try
            {
                var adminUserId = int.TryParse(User.FindFirst("sub")?.Value, out var uid) ? (int?)uid : null;
                var adminName = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
                var updated = await _orderService.UpdateOrderStatusAsync(id, request, adminUserId, adminName);
                return Ok(DTOs.ApiResponse<OrderDto>.SuccessResponse(updated));
            }
            catch (InvalidOperationException ex)
            {
                if (ex.Message.Contains("Invalid status transition"))
                    return BadRequest(DTOs.ApiResponse<object>.ErrorResponse(ex.Message, new List<string> { ex.Message }));

                if (ex.Message.Contains("Cannot transition") || ex.Message.Contains("cannot be modified"))
                    return Conflict(DTOs.ApiResponse<object>.ErrorResponse(ex.Message, new List<string> { ex.Message }));

                return NotFound(DTOs.ApiResponse<object>.ErrorResponse(ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating order status");
                return StatusCode(500, DTOs.ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }
    }
}
