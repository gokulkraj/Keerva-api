using KeervaBotonics.API.Data;
using KeervaBotonics.API.Models;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Services
{
    public class FileStorageService : IFileStorageService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<FileStorageService> _logger;
        private const long MaxFileSize = 5 * 1024 * 1024; // 5MB
        private readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        public FileStorageService(IWebHostEnvironment environment, ILogger<FileStorageService> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        public async Task<(bool success, string message, string? filePath)> SaveImageAsync(IFormFile file, string directory)
        {
            if (file == null || file.Length == 0)
                return (false, "No file provided", null);

            if (file.Length > MaxFileSize)
                return (false, "File size exceeds 5MB limit", null);

            var extension = Path.GetExtension(file.FileName).ToLower();
            if (!AllowedExtensions.Contains(extension))
                return (false, "Only JPEG, PNG, and WEBP files are allowed", null);

            try
            {
                var uploadsFolder = Path.Combine(_environment.WebRootPath, directory);
                Directory.CreateDirectory(uploadsFolder);

                var fileName = $"{Guid.NewGuid()}{extension}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }

                var relativePath = $"/{directory}/{fileName}";
                _logger.LogInformation($"File saved successfully: {relativePath}");
                return (true, "File uploaded successfully", relativePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving file");
                return (false, "Error saving file", null);
            }
        }

        public bool DeleteImage(string filePath)
        {
            try
            {
                var fullPath = Path.Combine(_environment.WebRootPath, filePath.TrimStart('/'));
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                    _logger.LogInformation($"File deleted: {filePath}");
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting file: {filePath}");
                return false;
            }
        }
    }
}
