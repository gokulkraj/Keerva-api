using Microsoft.AspNetCore.Mvc;
using System.IO;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace KeervaBotonics.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ImagesController : ControllerBase
    {
        private readonly IWebHostEnvironment _environment;

        public ImagesController(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        [HttpGet("{category}/{filename}")]
        [Produces("application/octet-stream")]
        public IActionResult GetImage(string category, string filename)
        {
            try
            {
                // Security: prevent directory traversal attacks
                if (filename.Contains("..") || category.Contains(".."))
                {
                    return BadRequest("Invalid filename");
                }

                var imagePath = Path.Combine(_environment.WebRootPath, "uploads", category, filename);
                
                if (!System.IO.File.Exists(imagePath))
                {
                    return NotFound();
                }

                var extension = Path.GetExtension(filename).ToLowerInvariant();
                var contentType = extension switch
                {
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    ".gif" => "image/gif",
                    ".webp" => "image/webp",
                    _ => "application/octet-stream"
                };

                var fileBytes = System.IO.File.ReadAllBytes(imagePath);
                return File(fileBytes, contentType);
            }
            catch
            {
                return NotFound();
            }
        }
    }
}
