namespace KeervaBotonics.API.Models
{
    public class ContactInquiry
    {
        public int InquiryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Subject { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    }
}
