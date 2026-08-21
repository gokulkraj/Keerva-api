using KeervaBotonics.API.Data;
using KeervaBotonics.API.DTOs;
using KeervaBotonics.API.Models;
using KeervaBotonics.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace KeervaBotonics.API.Services
{
    public class ContactService : IContactService
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly ILogger<ContactService> _logger;

        public ContactService(AppDbContext context, IEmailService emailService, ILogger<ContactService> logger)
        {
            _context = context;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<(bool success, string message)> SubmitContactInquiryAsync(string name, string email, string? phone, string? subject, string message)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(message))
                return (false, "Name, email, and message are required");

            try
            {
                var inquiry = new ContactInquiry
                {
                    Name = name.Trim(),
                    Email = email.Trim(),
                    Phone = phone?.Trim(),
                    Subject = subject?.Trim(),
                    Message = message.Trim(),
                    IsRead = false,
                    SubmittedAt = DateTime.UtcNow
                };

                _context.ContactInquiries.Add(inquiry);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Contact inquiry received from {email}");

                // Fire and forget - notification failure shouldn't block the inquiry being saved
                #pragma warning disable CS4014
                _emailService.SendContactInquiryNotificationAsync(inquiry.Name, inquiry.Email, inquiry.Phone, inquiry.Subject, inquiry.Message);
                #pragma warning restore CS4014

                return (true, "Thank you for reaching out. We will get back to you soon.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting contact inquiry");
                return (false, "Error submitting contact inquiry");
            }
        }

        public async Task<object> GetAdminInquiriesAsync(int page, int pageSize, string? search, bool? isRead)
        {
            var query = _context.ContactInquiries.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(x => x.Name.Contains(term) || x.Email.Contains(term) || x.Message.Contains(term));
            }

            if (isRead.HasValue)
            {
                query = query.Where(x => x.IsRead == isRead.Value);
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(x => x.SubmittedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new
                {
                    x.InquiryId,
                    x.Name,
                    x.Email,
                    x.Phone,
                    x.Subject,
                    x.Message,
                    x.IsRead,
                    x.SubmittedAt
                })
                .ToListAsync();

            return new PaginatedResponse<object>
            {
                Items = items.Cast<object>().ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            };
        }

        public async Task<object?> GetInquiryByIdAsync(int id)
        {
            return await _context.ContactInquiries
                .Where(x => x.InquiryId == id)
                .Select(x => new
                {
                    x.InquiryId,
                    x.Name,
                    x.Email,
                    x.Phone,
                    x.Subject,
                    x.Message,
                    x.IsRead,
                    x.SubmittedAt
                })
                .FirstOrDefaultAsync();
        }

        public async Task<object?> MarkInquiryAsReadAsync(int id, bool isRead)
        {
            var inquiry = await _context.ContactInquiries.FindAsync(id);
            if (inquiry == null)
                return null;

            inquiry.IsRead = isRead;
            await _context.SaveChangesAsync();

            return new
            {
                inquiry.InquiryId,
                inquiry.Name,
                inquiry.Email,
                inquiry.Phone,
                inquiry.Subject,
                inquiry.Message,
                inquiry.IsRead,
                inquiry.SubmittedAt
            };
        }
    }
}
