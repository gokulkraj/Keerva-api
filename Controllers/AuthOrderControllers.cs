using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using KeervaBotonics.API.DTOs;
using KeervaBotonics.API.DTOs.Requests;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(IAuthService authService, ILogger<AuthController> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        [HttpPost("login")]
        public async Task<ActionResult<ApiResponse<object>>> Login([FromBody] LoginRequest request)
        {
            try
            {
                var result = await _authService.LoginAsync(request);
                return Ok(ApiResponse<object>.SuccessResponse(result));
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized(ApiResponse<object>.ErrorResponse("Invalid email or password. Please try again."));
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(423, ApiResponse<object>.ErrorResponse(ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [Authorize]
        [HttpPost("logout")]
        public IActionResult Logout()
        {
            // Token invalidation would typically happen on the client side
            return Ok(ApiResponse<object>.SuccessResponse((object?)null, "Logged out successfully"));
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<ActionResult<ApiResponse<object>>> GetCurrentUser()
        {
            try
            {
                var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
                if (string.IsNullOrEmpty(email))
                    return Unauthorized(ApiResponse<object>.ErrorResponse("Unauthorized"));

                var user = await _authService.GetAdminUserByEmailAsync(email);
                if (user == null)
                    return NotFound(ApiResponse<object>.ErrorResponse("User not found"));

                var response = new
                {
                    user.AdminUserId,
                    user.FullName,
                    user.Email,
                    user.Role
                };

                return Ok(ApiResponse<object>.SuccessResponse(response));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching current user");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }
    }

    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(IOrderService orderService, ILogger<OrdersController> logger)
        {
            _orderService = orderService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse<object>>> PlaceOrder([FromBody] PlaceOrderRequest request)
        {
            try
            {
                var result = await _orderService.PlaceOrderAsync(request);
                return StatusCode(201, ApiResponse<object>.SuccessResponse(result, "Order placed successfully"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message, new List<string> { ex.Message }));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Order placement hit a database conflict (likely a concurrent order-number collision)");
                return Conflict(ApiResponse<object>.ErrorResponse("This order could not be placed due to a temporary conflict. Please try again."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error placing order");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [Authorize]
        [HttpGet]
        public async Task<ActionResult<ApiResponse<object>>> GetOrders(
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
                return Ok(ApiResponse<object>.SuccessResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching orders");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [Authorize]
        [HttpGet("{id}")]
        public async Task<ActionResult<ApiResponse<object>>> GetOrderById([FromRoute] int id)
        {
            try
            {
                var result = await _orderService.GetOrderByIdAsync(id);
                if (result == null)
                    return NotFound(ApiResponse<object>.ErrorResponse("Order not found"));

                return Ok(ApiResponse<object>.SuccessResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching order");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [Authorize]
        [HttpPatch("{id}/status")]
        public async Task<ActionResult<ApiResponse<object>>> UpdateOrderStatus([FromRoute] int id, [FromBody] UpdateOrderStatusRequest request)
        {
            try
            {
                var adminUserId = int.TryParse(User.FindFirst("sub")?.Value, out var uid) ? (int?)uid : null;
                var adminName = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
                var result = await _orderService.UpdateOrderStatusAsync(id, request, adminUserId, adminName);
                return Ok(ApiResponse<object>.SuccessResponse(result));
            }
            catch (InvalidOperationException ex)
            {
                if (ex.Message.Contains("Invalid status transition"))
                    return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message, new List<string> { ex.Message }));
                
                if (ex.Message.Contains("Cannot transition"))
                    return Conflict(ApiResponse<object>.ErrorResponse(ex.Message, new List<string> { ex.Message }));

                return NotFound(ApiResponse<object>.ErrorResponse(ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating order status");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }
    }
}
