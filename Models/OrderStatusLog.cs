namespace KeervaBotonics.API.Models
{
    public class OrderStatusLog
    {
        public int LogId { get; set; }
        public int OrderId { get; set; }
        public OrderStatus? FromStatus { get; set; }
        public OrderStatus ToStatus { get; set; }
        public string ChangedBy { get; set; } = string.Empty;
        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
        public string? Notes { get; set; }

        // Navigation
        public Order? Order { get; set; }
    }
}
