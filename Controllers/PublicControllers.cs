using Microsoft.AspNetCore.Mvc;
using KeervaBotonics.API.DTOs;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;
        private readonly ILogger<CategoriesController> _logger;

        public CategoriesController(ICategoryService categoryService, ILogger<CategoriesController> logger)
        {
            _categoryService = categoryService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<object>>> GetCategories([FromQuery] bool includeProductCount = false)
        {
            try
            {
                var categories = await _categoryService.GetActiveCategoriesAsync(includeProductCount);
                return Ok(ApiResponse<object>.SuccessResponse(categories));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching categories");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }
    }

    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;
        private readonly ILogger<ProductsController> _logger;

        public ProductsController(IProductService productService, ILogger<ProductsController> logger)
        {
            _productService = productService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<object>>> GetProducts(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 12,
            [FromQuery] string? search = null,
            [FromQuery] string? categorySlug = null,
            [FromQuery] string? sort = null)
        {
            try
            {
                var result = await _productService.GetProductsAsync(page, pageSize, search, categorySlug, sort);
                return Ok(ApiResponse<object>.SuccessResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching products");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [HttpGet("featured")]
        public async Task<ActionResult<ApiResponse<object>>> GetFeaturedProducts([FromQuery] int limit = 8)
        {
            try
            {
                var result = await _productService.GetFeaturedProductsAsync(limit);
                return Ok(ApiResponse<object>.SuccessResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching featured products");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ApiResponse<object>>> GetProductById([FromRoute] int id)
        {
            try
            {
                var result = await _productService.GetProductByIdAsync(id);
                if (result == null)
                    return NotFound(ApiResponse<object>.ErrorResponse("Product not found"));

                return Ok(ApiResponse<object>.SuccessResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching product");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }

        [HttpGet("{id}/related")]
        public async Task<ActionResult<ApiResponse<object>>> GetRelatedProducts([FromRoute] int id, [FromQuery] int limit = 4)
        {
            try
            {
                var result = await _productService.GetRelatedProductsAsync(id, limit);
                return Ok(ApiResponse<object>.SuccessResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching related products");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }
    }

    [ApiController]
    [Route("api/[controller]")]
    public class ContactController : ControllerBase
    {
        private readonly IContactService _contactService;
        private readonly ILogger<ContactController> _logger;

        public ContactController(IContactService contactService, ILogger<ContactController> logger)
        {
            _contactService = contactService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse<object>>> SubmitContactInquiry([FromBody] DTOs.Requests.ContactInquiryRequest request)
        {
            try
            {
                var (success, message) = await _contactService.SubmitContactInquiryAsync(request.Name, request.Email, request.Phone, request.Subject, request.Message);
                if (!success)
                    return BadRequest(ApiResponse<object>.ErrorResponse(message));

                return Ok(ApiResponse<object>.SuccessResponse((object?)null, message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting contact inquiry");
                return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error"));
            }
        }
    }
}
