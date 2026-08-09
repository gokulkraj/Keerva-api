using Microsoft.EntityFrameworkCore;
using KeervaBotonics.API.Data;
using KeervaBotonics.API.Models;
using KeervaBotonics.API.DTOs;
using KeervaBotonics.API.DTOs.Requests;
using KeervaBotonics.API.DTOs.Responses;
using KeervaBotonics.API.Helpers;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<CategoryService> _logger;

        public CategoryService(AppDbContext context, ILogger<CategoryService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<CategoryDto>> GetActiveCategoriesAsync(bool includeProductCount = false)
        {
            var query = _context.Categories.Where(c => c.IsActive);

            if (includeProductCount)
            {
                return await query
                    .Include(c => c.Products)
                    .Select(c => new CategoryDto
                    {
                        CategoryId = c.CategoryId,
                        Name = c.Name,
                        Slug = c.Slug,
                        Description = c.Description,
                        IsActive = c.IsActive,
                        ProductCount = c.Products.Count(p => p.IsActive && !p.IsDeleted)
                    })
                    .ToListAsync();
            }

            return await query
                .Select(c => new CategoryDto
                {
                    CategoryId = c.CategoryId,
                    Name = c.Name,
                    Slug = c.Slug,
                    Description = c.Description,
                    IsActive = c.IsActive
                })
                .ToListAsync();
        }

        public async Task<PaginatedResponse<CategoryDto>> GetCategoriesAsync(int page, int pageSize, string? search)
        {
            var query = _context.Categories.AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(c => c.Name.ToLower().Contains(search.ToLower()));

            var totalCount = await query.CountAsync();
            var categories = await query
                .Include(c => c.Products)
                .OrderBy(c => c.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new CategoryDto
                {
                    CategoryId = c.CategoryId,
                    Name = c.Name,
                    Slug = c.Slug,
                    Description = c.Description,
                    IsActive = c.IsActive,
                    ProductCount = c.Products.Count()
                })
                .ToListAsync();

            return new PaginatedResponse<CategoryDto>
            {
                Items = categories,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            };
        }

        public async Task<CategoryDto?> GetCategoryByIdAsync(int id)
        {
            var category = await _context.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.CategoryId == id);
            if (category == null) return null;

            return new CategoryDto
            {
                CategoryId = category.CategoryId,
                Name = category.Name,
                Slug = category.Slug,
                Description = category.Description,
                IsActive = category.IsActive,
                ProductCount = category.Products.Count()
            };
        }

        public async Task<CategoryDto?> GetCategoryBySlugAsync(string slug)
        {
            var category = await _context.Categories.FirstOrDefaultAsync(c => c.Slug == slug && c.IsActive);
            if (category == null) return null;

            return new CategoryDto
            {
                CategoryId = category.CategoryId,
                Name = category.Name,
                Slug = category.Slug,
                Description = category.Description,
                IsActive = category.IsActive
            };
        }

        public async Task<(bool success, string message, CategoryDto? data)> CreateCategoryAsync(Category category)
        {
            if (await _context.Categories.AnyAsync(c => c.Name == category.Name))
                return (false, "Category with this name already exists", null);

            if (await _context.Categories.AnyAsync(c => c.Slug == category.Slug))
                return (false, "Category with this slug already exists", null);

            try
            {
                _context.Categories.Add(category);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Category created: {category.Name}");

                return (true, "Category created successfully", new CategoryDto
                {
                    CategoryId = category.CategoryId,
                    Name = category.Name,
                    Slug = category.Slug,
                    Description = category.Description,
                    IsActive = category.IsActive
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating category");
                return (false, "Error creating category", null);
            }
        }

        public async Task<(bool success, string message, CategoryDto? data)> UpdateCategoryAsync(int id, Category category)
        {
            var existingCategory = await _context.Categories.FindAsync(id);
            if (existingCategory == null)
                return (false, "Category not found", null);

            if (category.Name != existingCategory.Name && await _context.Categories.AnyAsync(c => c.Name == category.Name && c.CategoryId != id))
                return (false, "Category with this name already exists", null);

            if (category.Slug != existingCategory.Slug && await _context.Categories.AnyAsync(c => c.Slug == category.Slug && c.CategoryId != id))
                return (false, "Category with this slug already exists", null);

            try
            {
                existingCategory.Name = category.Name;
                existingCategory.Slug = category.Slug.ToLower();
                existingCategory.Description = category.Description;
                existingCategory.IsActive = category.IsActive;
                existingCategory.UpdatedAt = DateTime.UtcNow;

                _context.Categories.Update(existingCategory);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Category updated: {category.Name}");

                return (true, "Category updated successfully", new CategoryDto
                {
                    CategoryId = existingCategory.CategoryId,
                    Name = existingCategory.Name,
                    Slug = existingCategory.Slug,
                    Description = existingCategory.Description,
                    IsActive = existingCategory.IsActive
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating category");
                return (false, "Error updating category", null);
            }
        }

        

        // Adapter for admin controller compatibility
        public async Task<PaginatedResponse<CategoryDto>> GetAdminCategoriesAsync(int page = 1, int pageSize = 20, string? search = null)
        {
            return await GetCategoriesAsync(page, pageSize, search);
        }

        public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request)
        {
            var category = new Category
            {
                Name = request.Name,
                Slug = request.Slug.ToLower(),
                Description = request.Description,
                IsActive = request.IsActive
            };

            var (success, message, data) = await CreateCategoryAsync(category);
            if (!success)
                throw new InvalidOperationException(message);

            return data!;
        }

        public async Task<CategoryDto> UpdateCategoryAsync(int id, UpdateCategoryRequest request)
        {
            var category = new Category
            {
                Name = request.Name,
                Slug = request.Slug.ToLower(),
                Description = request.Description,
                IsActive = request.IsActive
            };

            var (success, message, data) = await UpdateCategoryAsync(id, category);
            if (!success)
                throw new InvalidOperationException(message);

            return data!;
        }

        public async Task DeleteCategoryAsync(int id)
        {
            var (success, message) = await DeleteCategoryInternalAsync(id);
            if (!success)
                throw new InvalidOperationException(message);
        }

        // Internal delete that returns status tuple
        private async Task<(bool success, string message)> DeleteCategoryInternalAsync(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Products)
                .FirstOrDefaultAsync(c => c.CategoryId == id);

            if (category == null)
                return (false, "Category not found");

            if (category.Products.Any())
                return (false, "Cannot delete category with assigned products");

            try
            {
                _context.Categories.Remove(category);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Category deleted: {category.Name}");
                return (true, "Category deleted successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting category");
                return (false, "Error deleting category");
            }
        }
    }
}
