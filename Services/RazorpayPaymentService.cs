using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using KeervaBotonics.API.Data;
using KeervaBotonics.API.DTOs.Requests;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Services
{
    public class RazorpayPaymentService : IPaymentService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<RazorpayPaymentService> _logger;
        private readonly HttpClient _httpClient;

        public RazorpayPaymentService(AppDbContext context, IConfiguration configuration, ILogger<RazorpayPaymentService> logger, HttpClient httpClient)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
            _httpClient = httpClient;
        }

        public async Task<RazorpayOrderResult> CreateRazorpayOrderAsync(List<OrderItemRequest> items)
        {
            var (keyId, keySecret) = GetCredentials();

            var amount = await ComputeAmountAsync(items);
            var amountInPaise = (long)Math.Round(amount * 100, MidpointRounding.AwayFromZero);

            var payload = new
            {
                amount = amountInPaise,
                currency = "INR",
                receipt = Guid.NewGuid().ToString("N")
            };

            var request = new HttpRequestMessage(HttpMethod.Post, "https://api.razorpay.com/v1/orders")
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{keyId}:{keySecret}")));

            var response = await _httpClient.SendAsync(request);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Razorpay order creation failed. Status: {StatusCode}. Response: {Response}", response.StatusCode, responseBody);
                throw new InvalidOperationException("Could not initiate payment. Please try again.");
            }

            using var doc = JsonDocument.Parse(responseBody);
            var razorpayOrderId = doc.RootElement.GetProperty("id").GetString()
                ?? throw new InvalidOperationException("Could not initiate payment. Please try again.");

            return new RazorpayOrderResult
            {
                RazorpayOrderId = razorpayOrderId,
                Amount = amount,
                Currency = "INR"
            };
        }

        public bool VerifySignature(string razorpayOrderId, string razorpayPaymentId, string razorpaySignature)
        {
            var (_, keySecret) = GetCredentials();

            var payload = Encoding.UTF8.GetBytes($"{razorpayOrderId}|{razorpayPaymentId}");
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(keySecret));
            var computedHash = hmac.ComputeHash(payload);
            var computedSignature = Convert.ToHexString(computedHash).ToLowerInvariant();

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computedSignature),
                Encoding.UTF8.GetBytes(razorpaySignature));
        }

        private async Task<decimal> ComputeAmountAsync(List<OrderItemRequest> items)
        {
            var productIds = items.Select(i => i.ProductId).ToList();
            var products = await _context.Products
                .Where(p => productIds.Contains(p.ProductId))
                .ToListAsync();

            decimal total = 0;
            foreach (var item in items)
            {
                var product = products.FirstOrDefault(p => p.ProductId == item.ProductId);
                if (product == null)
                    throw new InvalidOperationException($"Product with ID {item.ProductId} not found");

                if (!product.IsActive || product.IsDeleted)
                    throw new InvalidOperationException($"Product {product.Name} is not available");

                total += product.Price * item.Quantity;
            }

            return total;
        }

        private (string KeyId, string KeySecret) GetCredentials()
        {
            var keyId = _configuration["Razorpay:KeyId"];
            var keySecret = _configuration["Razorpay:KeySecret"];

            if (string.IsNullOrWhiteSpace(keyId) || string.IsNullOrWhiteSpace(keySecret))
                throw new InvalidOperationException("Payment gateway is not configured");

            return (keyId, keySecret);
        }
    }
}
