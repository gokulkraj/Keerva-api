namespace KeervaBotonics.API.Services.Interfaces
{
    public interface IFileStorageService
    {
        Task<(bool success, string message, string? filePath)> SaveImageAsync(IFormFile file, string directory);
        bool DeleteImage(string filePath);
    }

    public interface IContactService
    {
        Task<(bool success, string message)> SubmitContactInquiryAsync(string name, string email, string? phone, string? subject, string message);
        Task<object> GetAdminInquiriesAsync(int page, int pageSize, string? search, bool? isRead);
        Task<object?> GetInquiryByIdAsync(int id);
        Task<object?> MarkInquiryAsReadAsync(int id, bool isRead);
    }
}
