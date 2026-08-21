using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using KeervaBotonics.API.DTOs;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Controllers.Admin
{
    [Authorize]
    [ApiController]
    [Route("api/admin/[controller]")]
    public class ContactInquiriesController : ControllerBase
    {
        private readonly IContactService _contactService;
        private readonly ILogger<ContactInquiriesController> _logger;

        public ContactInquiriesController(IContactService contactService, ILogger<ContactInquiriesController> logger)
        {
            _contactService = contactService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<object>>> GetInquiries(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            [FromQuery] bool? isRead = null)
        {
            try
            {
                var result = await _contactService.GetAdminInquiriesAsync(page, pageSize, search, isRead);
                return Ok(ApiResponse<object>.SuccessResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching admin inquiries");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ApiResponse<object>>> GetInquiryById([FromRoute] int id)
        {
            try
            {
                var inquiry = await _contactService.GetInquiryByIdAsync(id);
                if (inquiry == null)
                    return NotFound(ApiResponse<object>.ErrorResponse("Inquiry not found"));

                return Ok(ApiResponse<object>.SuccessResponse(inquiry));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching inquiry {InquiryId}", id);
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [HttpPatch("{id}/read")]
        public async Task<ActionResult<ApiResponse<object>>> MarkInquiryAsRead([FromRoute] int id, [FromBody] UpdateReadStatusRequest request)
        {
            try
            {
                var inquiry = await _contactService.MarkInquiryAsReadAsync(id, request.IsRead);
                if (inquiry == null)
                    return NotFound(ApiResponse<object>.ErrorResponse("Inquiry not found"));

                return Ok(ApiResponse<object>.SuccessResponse(inquiry));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating inquiry status {InquiryId}", id);
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }
    }

    public class UpdateReadStatusRequest
    {
        public bool IsRead { get; set; }
    }
}
