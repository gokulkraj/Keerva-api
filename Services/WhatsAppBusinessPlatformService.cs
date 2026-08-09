using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Services
{
    public class WhatsAppBusinessPlatformService : IWhatsAppService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<WhatsAppBusinessPlatformService> _logger;
        private readonly HttpClient _httpClient;

        public WhatsAppBusinessPlatformService(IConfiguration configuration, ILogger<WhatsAppBusinessPlatformService> logger, HttpClient httpClient)
        {
            _configuration = configuration;
            _logger = logger;
            _httpClient = httpClient;
        }

        public async Task SendOrderNotificationAsync(string phoneNumber, string customerName, string orderNumber, decimal totalAmount, List<string> items)
        {
            try
            {
                var accessToken = _configuration["WhatsApp:AccessToken"];
                var phoneNumberId = _configuration["WhatsApp:PhoneNumberId"];

                if (string.IsNullOrWhiteSpace(accessToken) || string.IsNullOrWhiteSpace(phoneNumberId) ||
                    accessToken.Contains("your") || phoneNumberId.Contains("your"))
                {
                    _logger.LogWarning("WhatsApp Business Platform credentials are not configured. Skipping notification.");
                    return;
                }

                var formattedPhone = NormalizePhoneNumber(phoneNumber);
                var messageBody = BuildMessage(customerName, orderNumber, totalAmount, items);

                var payload = new
                {
                    messaging_product = "whatsapp",
                    to = formattedPhone,
                    type = "text",
                    text = new { body = messageBody }
                };

                var request = new HttpRequestMessage(HttpMethod.Post, $"https://graph.facebook.com/v22.0/{phoneNumberId}/messages")
                {
                    Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
                };

                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                var response = await _httpClient.SendAsync(request);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("WhatsApp Business Platform message sent successfully for order {OrderNumber}", orderNumber);
                }
                else
                {
                    _logger.LogWarning("WhatsApp Business Platform send failed. Status: {StatusCode}. Response: {Response}", response.StatusCode, responseBody);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send WhatsApp Business Platform order notification");
            }
        }

        private static string NormalizePhoneNumber(string phoneNumber)
        {
            var digits = new string(phoneNumber.Where(char.IsDigit).ToArray());
            if (digits.Length == 10)
            {
                return "+91" + digits;
            }

            if (digits.Length > 10 && !digits.StartsWith("91"))
            {
                return "+" + digits;
            }

            return "+" + digits;
        }

        private static string BuildMessage(string customerName, string orderNumber, decimal totalAmount, List<string> items)
        {
            var itemList = items.Count > 0 ? string.Join("\n• ", items) : "-";
            return $"Hi {customerName},\n\nThank you for your order with Keerva Botanics.\n\nOrder Number: {orderNumber}\nTotal: ₹{totalAmount:F2}\n\nItems:\n• {itemList}\n\nWe will update you as your order progresses.";
        }
    }
}
