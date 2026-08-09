using KeervaBotonics.API.Services.Interfaces;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace KeervaBotonics.API.Services
{
    public class WhatsAppService : IWhatsAppService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<WhatsAppService> _logger;
        private readonly HttpClient _httpClient;

        public WhatsAppService(IConfiguration configuration, ILogger<WhatsAppService> logger, HttpClient httpClient)
        {
            _configuration = configuration;
            _logger = logger;
            _httpClient = httpClient;
        }

        public async Task SendOrderNotificationAsync(string phoneNumber, string customerName, string orderNumber, decimal totalAmount, List<string> items)
        {
            try
            {
                var apiEndpoint = _configuration["WhatsApp:ApiEndpoint"];
                var apiKey = _configuration["WhatsApp:ApiKey"];
                var senderPhoneId = _configuration["WhatsApp:SenderPhoneId"];
                var businessPhoneNumber = _configuration["WhatsApp:BusinessPhoneNumber"];

                // Format phone number - ensure it includes country code
                string formattedPhone = phoneNumber.Replace("+", "").Replace("-", "").Replace(" ", "");
                if (!formattedPhone.StartsWith("91"))
                    formattedPhone = "91" + formattedPhone.Substring(Math.Max(0, formattedPhone.Length - 10));

                var message = GenerateOrderMessage(customerName, orderNumber, totalAmount, items);

                // Using Twilio WhatsApp API format (or alternative WhatsApp Business API)
                var payload = new
                {
                    messaging_product = "whatsapp",
                    to = formattedPhone,
                    type = "template",
                    template = new
                    {
                        name = "order_confirmation",
                        language = new { code = "en" },
                        components = new[]
                        {
                            new
                            {
                                type = "body",
                                parameters = new[]
                                {
                                    new { type = "text", text = customerName },
                                    new { type = "text", text = orderNumber },
                                    new { type = "text", text = totalAmount.ToString("F2") }
                                }
                            }
                        }
                    }
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // Add authorization header
                _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

                var response = await _httpClient.PostAsync($"{apiEndpoint}/v18.0/{senderPhoneId}/messages", content);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation($"WhatsApp notification sent to {formattedPhone} for order {orderNumber}");
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning($"Failed to send WhatsApp notification: {error}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error sending WhatsApp notification: {ex.Message}");
                // Don't throw - notification failure shouldn't block order creation
            }
        }

        private string GenerateOrderMessage(string customerName, string orderNumber, decimal totalAmount, List<string> items)
        {
            var itemsList = string.Join("\n• ", items);
            return $@"Hi {customerName},

Thank you for your order! 🌿

Order #{orderNumber}
Total: ₹{totalAmount:F2}

Items:
• {itemsList}

We'll notify you once your order ships. Thank you for choosing Keerva Botanics!";
        }
    }
}
