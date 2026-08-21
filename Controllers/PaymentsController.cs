using Microsoft.AspNetCore.Mvc;
using KeervaBotonics.API.DTOs;
using KeervaBotonics.API.DTOs.Requests;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase
    {
        private readonly IPaymentService _paymentService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<PaymentsController> _logger;

        public PaymentsController(IPaymentService paymentService, IConfiguration configuration, ILogger<PaymentsController> logger)
        {
            _paymentService = paymentService;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost("razorpay-order")]
        public async Task<ActionResult<ApiResponse<object>>> CreateRazorpayOrder([FromBody] CreateRazorpayOrderRequest request)
        {
            try
            {
                var result = await _paymentService.CreateRazorpayOrderAsync(request.Items);
                var response = new
                {
                    razorpayOrderId = result.RazorpayOrderId,
                    amount = result.Amount,
                    currency = result.Currency,
                    keyId = _configuration["Razorpay:KeyId"]
                };
                return Ok(ApiResponse<object>.SuccessResponse(response));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message, new List<string> { ex.Message }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating Razorpay order");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }
    }
}
