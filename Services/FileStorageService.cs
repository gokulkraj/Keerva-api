using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Services
{
    public class FileStorageService : IFileStorageService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<FileStorageService> _logger;
        private const long MaxFileSize = 5 * 1024 * 1024; // 5MB
        private readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        public FileStorageService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<FileStorageService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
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

            if (!await HasValidImageSignatureAsync(file))
                return (false, "File content does not match a valid JPEG, PNG, or WEBP image", null);

            var privateKey = _configuration["ImageKit:PrivateKey"];
            if (string.IsNullOrWhiteSpace(privateKey))
            {
                _logger.LogError("ImageKit:PrivateKey is not configured");
                return (false, "Image upload is not configured", null);
            }

            try
            {
                var fileName = $"{Guid.NewGuid()}{extension}";
                var client = _httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                    "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{privateKey}:")));

                using var content = new MultipartFormDataContent();
                using var fileStream = file.OpenReadStream();
                using var streamContent = new StreamContent(fileStream);
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
                content.Add(streamContent, "file", fileName);
                content.Add(new StringContent(fileName), "fileName");
                content.Add(new StringContent($"/{directory}"), "folder");
                content.Add(new StringContent("false"), "useUniqueFileName");

                var response = await client.PostAsync("https://upload.imagekit.io/api/v1/files/upload", content);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("ImageKit upload failed ({StatusCode}): {Body}", response.StatusCode, responseBody);
                    return (false, "Error uploading image", null);
                }

                using var doc = JsonDocument.Parse(responseBody);
                var url = doc.RootElement.GetProperty("url").GetString();
                if (string.IsNullOrWhiteSpace(url))
                    return (false, "ImageKit did not return a file URL", null);

                _logger.LogInformation("File uploaded to ImageKit: {Url}", url);
                return (true, "File uploaded successfully", url);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading file to ImageKit");
                return (false, "Error saving file", null);
            }
        }

        private static async Task<bool> HasValidImageSignatureAsync(IFormFile file)
        {
            var header = new byte[12];
            using (var stream = file.OpenReadStream())
            {
                var read = await stream.ReadAsync(header.AsMemory(0, header.Length));
                if (read < 4) return false;
            }

            // JPEG: FF D8 FF
            if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) return true;

            // PNG: 89 50 4E 47 0D 0A 1A 0A
            if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47) return true;

            // WEBP: "RIFF" .... "WEBP"
            if (header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50) return true;

            return false;
        }

        public bool DeleteImage(string filePath)
        {
            // ImageKit's delete API requires a fileId, which isn't derivable from the public
            // URL alone and isn't currently tracked in the database. Rather than silently
            // pretend deletion succeeded (or add a schema migration for a secondary cleanup
            // concern), this is a deliberate no-op for ImageKit-hosted files: the old file
            // is simply orphaned in ImageKit storage when a product image is replaced.
            if (filePath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                filePath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation("Skipping remote delete for ImageKit-hosted file (no fileId tracked): {FilePath}", filePath);
                return false;
            }

            return false;
        }
    }
}
