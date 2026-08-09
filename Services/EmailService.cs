using System.Net;
using System.Net.Mail;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendOrderConfirmationAsync(string customerEmail, string customerName, string orderNumber, decimal totalAmount, List<string> items)
        {
            try
            {
                var smtpServer = _configuration["Email:SmtpServer"];
                var smtpPort = int.Parse(_configuration["Email:SmtpPort"] ?? "587");
                var senderEmail = _configuration["Email:SenderEmail"];
                var senderPassword = _configuration["Email:SenderPassword"];
                var senderName = _configuration["Email:SenderName"] ?? "Keerva Botanics";

                using (var client = new SmtpClient(smtpServer, smtpPort))
                {
                    client.EnableSsl = true;
                    client.Credentials = new NetworkCredential(senderEmail, senderPassword);

                    if (string.IsNullOrWhiteSpace(senderEmail))
                    {
                        _logger.LogWarning("Email sender is not configured. Skipping sending email.");
                        return;
                    }

                    if (string.IsNullOrWhiteSpace(customerEmail))
                    {
                        _logger.LogWarning("Customer email is empty. Skipping sending email.");
                        return;
                    }

                        var mailMessage = new MailMessage();
                        mailMessage.From = new MailAddress(senderEmail, senderName);
                        mailMessage.To.Add(customerEmail);
                    mailMessage.Subject = $"Order Confirmation - {orderNumber}";
                    mailMessage.Body = GenerateOrderConfirmationHtml(customerName, orderNumber, totalAmount, items);
                    mailMessage.IsBodyHtml = true;

                    await client.SendMailAsync(mailMessage);
                    _logger.LogInformation($"Order confirmation email sent to {customerEmail} for order {orderNumber}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send order confirmation email: {ex.Message}");
                // Don't throw - email failure shouldn't block order creation
            }
        }

        private string GenerateOrderConfirmationHtml(string customerName, string orderNumber, decimal totalAmount, List<string> items)
        {
            var itemsList = string.Join("<li>", items);
            
            return $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                        .header {{ background: #2f3b26; color: white; padding: 20px; border-radius: 5px; }}
                        .header h1 {{ margin: 0; }}
                        .content {{ background: #f7f1e4; padding: 20px; margin-top: 20px; border-radius: 5px; }}
                        .items {{ margin: 20px 0; }}
                        .items li {{ padding: 8px 0; border-bottom: 1px solid #ddd; }}
                        .total {{ font-size: 18px; font-weight: bold; color: #2f3b26; margin-top: 20px; }}
                        .footer {{ text-align: center; margin-top: 30px; color: #666; font-size: 12px; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1>Thank you for your order!</h1>
                        </div>
                        <div class='content'>
                            <p>Hi {customerName},</p>
                            <p>We've received your order and are preparing it for shipment.</p>
                            
                            <h3>Order Details</h3>
                            <p><strong>Order Number:</strong> {orderNumber}</p>
                            
                            <h3>Items Ordered</h3>
                            <ul class='items'>
                                <li>{itemsList}</li>
                            </ul>
                            
                            <div class='total'>Total Amount: ₹{totalAmount:F2}</div>
                            
                            <p>You will receive another email once your order ships. If you have any questions, please contact us at info@keervabotanics.com or +91 73734 04282.</p>
                            
                            <p>Thank you for choosing Keerva Botanics!</p>
                        </div>
                        <div class='footer'>
                            <p>&copy; 2026 Keerva Botanics. All rights reserved.</p>
                        </div>
                    </div>
                </body>
                </html>";
        }
    }
}
