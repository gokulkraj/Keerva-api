using System.Text.Json;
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
        private readonly IOrderService _orderService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<PaymentsController> _logger;

        public PaymentsController(IPaymentService paymentService, IOrderService orderService, IConfiguration configuration, ILogger<PaymentsController> logger)
        {
            _paymentService = paymentService;
            _orderService = orderService;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost("razorpay-order")]
        public async Task<ActionResult<ApiResponse<object>>> CreateRazorpayOrder([FromBody] CreateRazorpayOrderRequest request)
        {
            try
            {
                var result = await _paymentService.CreateRazorpayOrderAsync(request.Items, request.Customer);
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

        // Called server-to-server by Razorpay, not by our frontend - authenticated via
        // X-Razorpay-Signature (HMAC over the raw body with the webhook secret), not JWT.
        // Reconciles payments that were captured on Razorpay's side but never resulted in
        // a local Order (e.g. the customer's browser closed before the checkout page's
        // final POST /api/Orders call completed).
        [HttpPost("webhook")]
        public async Task<IActionResult> RazorpayWebhook()
        {
            string rawBody;
            using (var reader = new StreamReader(Request.Body))
            {
                rawBody = await reader.ReadToEndAsync();
            }

            var signatureHeader = Request.Headers["X-Razorpay-Signature"].ToString();

            bool verified;
            try
            {
                verified = _paymentService.VerifyWebhookSignature(rawBody, signatureHeader);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Razorpay webhook received but the gateway is not configured");
                return StatusCode(500);
            }

            if (!verified)
            {
                _logger.LogWarning("Razorpay webhook signature verification failed");
                return BadRequest();
            }

            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                var eventType = doc.RootElement.GetProperty("event").GetString();

                if (eventType != "payment.captured")
                {
                    // Acknowledge and ignore - only payment.captured is handled in this pass.
                    return Ok();
                }

                var paymentEntity = doc.RootElement
                    .GetProperty("payload")
                    .GetProperty("payment")
                    .GetProperty("entity");

                var razorpayOrderId = paymentEntity.GetProperty("order_id").GetString()!;
                var razorpayPaymentId = paymentEntity.GetProperty("id").GetString()!;

                var notes = await _paymentService.GetOrderNotesAsync(razorpayOrderId);
                await _orderService.CreateOrderFromWebhookAsync(razorpayOrderId, razorpayPaymentId, notes);

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing Razorpay webhook");
                return StatusCode(500);
            }
        }
    }
}
