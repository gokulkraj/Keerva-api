using Resend;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Services
{
    public class EmailService : IEmailService
    {
        private readonly IResend _resend;
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IResend resend, IConfiguration configuration, ILogger<EmailService> logger)
        {
            _resend = resend;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendOrderConfirmationAsync(string customerEmail, string customerName, string orderNumber, decimal totalAmount, List<string> items)
        {
            if (string.IsNullOrWhiteSpace(customerEmail))
            {
                _logger.LogWarning("Customer email is empty. Skipping order confirmation email.");
                return;
            }

            try
            {
                var senderEmail = _configuration["Resend:SenderEmail"] ?? "onboarding@resend.dev";
                var senderName = _configuration["Resend:SenderName"] ?? "Keerva Botanics";

                var message = new EmailMessage
                {
                    From = $"{senderName} <{senderEmail}>",
                    Subject = $"Order Confirmation - {orderNumber}",
                    HtmlBody = GenerateOrderConfirmationHtml(customerName, orderNumber, totalAmount, items)
                };
                message.To.Add(customerEmail);

                await _resend.EmailSendAsync(message);
                _logger.LogInformation($"Order confirmation email sent to {customerEmail} for order {orderNumber}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send order confirmation email for order {orderNumber}");
                // Don't throw - email failure shouldn't block order creation
            }
        }

        public async Task SendContactInquiryNotificationAsync(string name, string email, string? phone, string? subject, string message)
        {
            try
            {
                var senderEmail = _configuration["Resend:SenderEmail"] ?? "onboarding@resend.dev";
                var senderName = _configuration["Resend:SenderName"] ?? "Keerva Botanics";
                var notificationEmail = _configuration["Resend:NotificationEmail"];

                if (string.IsNullOrWhiteSpace(notificationEmail))
                {
                    _logger.LogWarning("Resend:NotificationEmail is not configured. Skipping contact inquiry notification email.");
                    return;
                }

                var emailMessage = new EmailMessage
                {
                    From = $"{senderName} <{senderEmail}>",
                    Subject = $"New enquiry: {(string.IsNullOrWhiteSpace(subject) ? "Website contact form" : subject)}",
                    HtmlBody = GenerateContactNotificationHtml(name, email, phone, subject, message)
                };
                emailMessage.To.Add(notificationEmail);

                await _resend.EmailSendAsync(emailMessage);
                _logger.LogInformation($"Contact inquiry notification email sent for enquiry from {email}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send contact inquiry notification email");
                // Don't throw - email failure shouldn't block the inquiry from being saved
            }
        }

        private static string GenerateOrderConfirmationHtml(string customerName, string orderNumber, decimal totalAmount, List<string> items)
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

        private static string GenerateContactNotificationHtml(string name, string email, string? phone, string? subject, string message)
        {
            return $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                        .header {{ background: #2f3b26; color: white; padding: 20px; border-radius: 5px; }}
                        .header h1 {{ margin: 0; font-size: 20px; }}
                        .content {{ background: #f7f1e4; padding: 20px; margin-top: 20px; border-radius: 5px; }}
                        .field {{ margin: 12px 0; }}
                        .field strong {{ display: inline-block; min-width: 80px; }}
                        .message-body {{ white-space: pre-wrap; background: white; padding: 12px; border-radius: 4px; margin-top: 8px; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1>New website enquiry</h1>
                        </div>
                        <div class='content'>
                            <div class='field'><strong>Name:</strong> {name}</div>
                            <div class='field'><strong>Email:</strong> {email}</div>
                            {(string.IsNullOrWhiteSpace(phone) ? "" : $"<div class='field'><strong>Phone:</strong> {phone}</div>")}
                            {(string.IsNullOrWhiteSpace(subject) ? "" : $"<div class='field'><strong>Subject:</strong> {subject}</div>")}
                            <div class='field'>
                                <strong>Message:</strong>
                                <div class='message-body'>{message}</div>
                            </div>
                        </div>
                    </div>
                </body>
                </html>";
        }
    }
}
