using KeervaBotonics.API.DTOs.Requests;

namespace KeervaBotonics.API.Services.Interfaces
{
    public class RazorpayOrderResult
    {
        public string RazorpayOrderId { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "INR";
    }

    public interface IPaymentService
    {
        Task<RazorpayOrderResult> CreateRazorpayOrderAsync(List<OrderItemRequest> items, CustomerDetailsRequest customer);
        bool VerifySignature(string razorpayOrderId, string razorpayPaymentId, string razorpaySignature);
        bool VerifyWebhookSignature(string rawBody, string signatureHeader);
        Task<Dictionary<string, string>> GetOrderNotesAsync(string razorpayOrderId);
    }
}
