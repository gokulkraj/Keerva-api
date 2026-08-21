namespace KeervaBotonics.API.Models
{
    public class Order
    {
        public int OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public int CustomerId { get; set; }
        public decimal TotalAmount { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.New;
        public DateTime? DeliveredAt { get; set; }
        public int? DeliveredByUserId { get; set; }
        public string? DeliveryProofNote { get; set; }
        public string? TrackingNumber { get; set; }
        public string? Courier { get; set; }
        public string? CancelReason { get; set; }
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.COD;
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;
        public string? RazorpayOrderId { get; set; }
        public string? RazorpayPaymentId { get; set; }
        public string? RazorpaySignature { get; set; }
        public string DeliveryAddressSnapshot { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public DateTime OrderedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public Customer? Customer { get; set; }
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public ICollection<OrderStatusLog> StatusLogs { get; set; } = new List<OrderStatusLog>();
    }
}
