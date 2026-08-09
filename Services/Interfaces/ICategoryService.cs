using KeervaBotonics.API.DTOs;
using KeervaBotonics.API.DTOs.Responses;
using KeervaBotonics.API.Models;

namespace KeervaBotonics.API.Services.Interfaces
{
    public interface ICategoryService
    {
        Task<List<CategoryDto>> GetActiveCategoriesAsync(bool includeProductCount = false);
        Task<PaginatedResponse<CategoryDto>> GetAdminCategoriesAsync(int page = 1, int pageSize = 20, string? search = null);
        Task<CategoryDto?> GetCategoryByIdAsync(int id);
        Task<CategoryDto> CreateCategoryAsync(KeervaBotonics.API.DTOs.Requests.CreateCategoryRequest request);
        Task<CategoryDto> UpdateCategoryAsync(int id, KeervaBotonics.API.DTOs.Requests.UpdateCategoryRequest request);
        Task DeleteCategoryAsync(int id);
    }
}
