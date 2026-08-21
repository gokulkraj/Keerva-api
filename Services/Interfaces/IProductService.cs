using KeervaBotonics.API.DTOs;
using KeervaBotonics.API.DTOs.Responses;
using KeervaBotonics.API.Models;

namespace KeervaBotonics.API.Services.Interfaces
{
    public interface IProductService
    {
        Task<PaginatedResponse<ProductSummaryDto>> GetProductsAsync(int page = 1, int pageSize = 12, string? search = null, string? categorySlug = null, string? sort = null);
        Task<ProductDto?> GetProductByIdAsync(int id);
        Task<List<ProductSummaryDto>> GetFeaturedProductsAsync(int limit = 8);
        Task<List<ProductSummaryDto>> GetRelatedProductsAsync(int productId, int limit = 4);
        Task<PaginatedResponse<ProductDto>> GetAdminProductsAsync(int page = 1, int pageSize = 20, string? search = null, int? categoryId = null, bool? isActive = null);
        Task<ProductDto?> GetAdminProductByIdAsync(int id);
        Task<ProductDto> CreateProductAsync(KeervaBotonics.API.DTOs.Requests.CreateProductRequest request);
        Task<ProductDto> UpdateProductAsync(int id, KeervaBotonics.API.DTOs.Requests.UpdateProductRequest request);
        Task DeleteProductAsync(int id);
    }
}
