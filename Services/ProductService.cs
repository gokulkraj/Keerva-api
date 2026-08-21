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
    public class ProductService : IProductService
    {
        private readonly AppDbContext _context;
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<ProductService> _logger;

        public ProductService(AppDbContext context, IFileStorageService fileStorageService, ILogger<ProductService> logger)
        {
            _context = context;
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        public async Task<PaginatedResponse<ProductSummaryDto>> GetProductsAsync(int page = 1, int pageSize = 12, string? search = null, string? categorySlug = null, string? sort = null)
        {
            var query = _context.Products
                .Where(p => p.IsActive && !p.IsDeleted)
                .Include(p => p.Category)
                .AsQueryable();

            // Apply category filter
            if (!string.IsNullOrEmpty(categorySlug))
            {
                query = query.Where(p => p.Category!.Slug == categorySlug);
            }

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.Name.ToLower().Contains(search.ToLower()) || 
                                       p.ShortDescription.ToLower().Contains(search.ToLower()));
            }

            // Apply sorting
            query = sort switch
            {
                "price_asc" => query.OrderBy(p => p.Price),
                "price_desc" => query.OrderByDescending(p => p.Price),
                "name_asc" => query.OrderBy(p => p.Name),
                "newest" => query.OrderByDescending(p => p.CreatedAt),
                "featured" => query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.CreatedAt),
                _ => query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.CreatedAt)
            };

            var totalCount = await query.CountAsync();
            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ProductSummaryDto
                {
                    ProductId = p.ProductId,
                    Name = p.Name,
                    Slug = p.Slug,
                    Price = p.Price,
                    PrimaryImageUrl = p.PrimaryImageUrl,
                    CategoryName = p.Category!.Name,
                    StockQuantity = p.StockQuantity
                })
                .ToListAsync();

            return new PaginatedResponse<ProductSummaryDto>
            {
                Items = products,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            };
        }

        public async Task<ProductDto?> GetProductByIdAsync(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.ProductImages.OrderBy(pi => pi.SortOrder))
                .FirstOrDefaultAsync(p => p.ProductId == id && p.IsActive && !p.IsDeleted);

            if (product == null) return null;

            return MapToProductDto(product);
        }

        public async Task<ProductDto?> GetAdminProductByIdAsync(int id)
        {
            // Unlike GetProductByIdAsync (the public lookup), this deliberately does not
            // filter on IsActive - an admin must be able to open the edit form for a
            // product that's currently hidden from the storefront.
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.ProductImages.OrderBy(pi => pi.SortOrder))
                .FirstOrDefaultAsync(p => p.ProductId == id && !p.IsDeleted);

            if (product == null) return null;

            return MapToProductDto(product);
        }

        public async Task<List<ProductSummaryDto>> GetFeaturedProductsAsync(int limit = 8)
        {
            return await _context.Products
                .Where(p => p.IsActive && !p.IsDeleted && p.IsFeatured)
                .Include(p => p.Category)
                .OrderByDescending(p => p.CreatedAt)
                .Take(limit)
                .Select(p => new ProductSummaryDto
                {
                    ProductId = p.ProductId,
                    Name = p.Name,
                    Slug = p.Slug,
                    Price = p.Price,
                    PrimaryImageUrl = p.PrimaryImageUrl,
                    CategoryName = p.Category!.Name,
                    StockQuantity = p.StockQuantity
                })
                .ToListAsync();
        }

        public async Task<List<ProductSummaryDto>> GetRelatedProductsAsync(int productId, int limit = 4)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null) return new();

            return await _context.Products
                .Where(p => p.CategoryId == product.CategoryId && p.ProductId != productId && p.IsActive && !p.IsDeleted)
                .Include(p => p.Category)
                .OrderByDescending(p => p.CreatedAt)
                .Take(limit)
                .Select(p => new ProductSummaryDto
                {
                    ProductId = p.ProductId,
                    Name = p.Name,
                    Slug = p.Slug,
                    Price = p.Price,
                    PrimaryImageUrl = p.PrimaryImageUrl,
                    CategoryName = p.Category!.Name,
                    StockQuantity = p.StockQuantity
                })
                .ToListAsync();
        }

        public async Task<PaginatedResponse<ProductDto>> GetAdminProductsAsync(int page = 1, int pageSize = 20, string? search = null, int? categoryId = null, bool? isActive = null)
        {
            var query = _context.Products.Where(p => !p.IsDeleted);

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId);

            if (isActive.HasValue)
                query = query.Where(p => p.IsActive == isActive);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(p => p.Name.ToLower().Contains(search.ToLower()));

            var totalCount = await query.CountAsync();
            var products = await query
                .Include(p => p.Category)
                .Include(p => p.ProductImages)
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var dtos = products.Select(MapToProductDto).ToList();

            return new PaginatedResponse<ProductDto>
            {
                Items = dtos,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            };
        }

        public async Task<ProductDto> CreateProductAsync(CreateProductRequest request)
        {
            var category = await _context.Categories.FindAsync(request.CategoryId);
            if (category == null)
                throw new InvalidOperationException("Category not found");

            if (!category.IsActive)
                throw new InvalidOperationException("Category is not active");

            var slug = SlugHelper.GenerateSlug(request.Name);
            
            // Check for duplicate slug
            if (await _context.Products.AnyAsync(p => p.Slug == slug))
                throw new InvalidOperationException("A product with this name already exists");

            var primaryImageUrl = string.Empty;
            if (request.PrimaryImage != null)
            {
                var (success, message, filePath) = await _fileStorageService.SaveImageAsync(request.PrimaryImage, "products");
                if (!success || string.IsNullOrEmpty(filePath))
                    throw new InvalidOperationException(message ?? "Failed to save primary image");

                primaryImageUrl = filePath!;
            }

            var product = new Product
            {
                CategoryId = request.CategoryId,
                Name = request.Name,
                Slug = slug,
                ShortDescription = request.ShortDescription,
                FullDescription = request.FullDescription,
                KeyBenefits = request.KeyBenefits,
                Price = request.Price,
                StockQuantity = request.StockQuantity,
                PrimaryImageUrl = primaryImageUrl,
                IsFeatured = request.IsFeatured,
                IsActive = request.IsActive
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            // Add additional images
            if (request.AdditionalImages != null && request.AdditionalImages.Count > 0)
            {
                foreach (var image in request.AdditionalImages)
                {
                    var (success, message, imageUrl) = await _fileStorageService.SaveImageAsync(image, "products");
                    if (!success || string.IsNullOrEmpty(imageUrl))
                        _logger.LogWarning("Failed to save additional image: {Message}", message);
                    else
                    {
                        _context.ProductImages.Add(new ProductImage
                        {
                            ProductId = product.ProductId,
                            ImageUrl = imageUrl!,
                            SortOrder = _context.ProductImages.Count()
                        });
                    }
                }
                await _context.SaveChangesAsync();
            }

            _logger.LogInformation($"Product created: {product.Name} (ID: {product.ProductId})");

            return await GetProductByIdAsync(product.ProductId) ?? throw new InvalidOperationException("Failed to retrieve created product");
        }

        public async Task<ProductDto> UpdateProductAsync(int id, UpdateProductRequest request)
        {
            var product = await _context.Products
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null)
                throw new InvalidOperationException("Product not found");

            var category = await _context.Categories.FindAsync(request.CategoryId);
            if (category == null)
                throw new InvalidOperationException("Category not found");

            if (!category.IsActive)
                throw new InvalidOperationException("Category is not active");

            product.CategoryId = request.CategoryId;
            product.Name = request.Name;
            product.ShortDescription = request.ShortDescription;
            product.FullDescription = request.FullDescription;
            product.KeyBenefits = request.KeyBenefits;
            product.Price = request.Price;
            product.StockQuantity = request.StockQuantity;
            product.IsFeatured = request.IsFeatured;
            product.IsActive = request.IsActive;
            product.UpdatedAt = DateTime.UtcNow;

            // Update primary image if provided
            if (request.PrimaryImage != null)
            {
                if (!string.IsNullOrEmpty(product.PrimaryImageUrl))
                    _fileStorageService.DeleteImage(product.PrimaryImageUrl);

                var (success, message, filePath) = await _fileStorageService.SaveImageAsync(request.PrimaryImage, "products");
                if (!success || string.IsNullOrEmpty(filePath))
                    throw new InvalidOperationException(message ?? "Failed to save primary image");

                product.PrimaryImageUrl = filePath!;
            }

            // Add additional images
            if (request.AdditionalImages != null && request.AdditionalImages.Count > 0)
            {
                foreach (var image in request.AdditionalImages)
                {
                    var (success, message, imageUrl) = await _fileStorageService.SaveImageAsync(image, "products");
                    if (!success || string.IsNullOrEmpty(imageUrl))
                        _logger.LogWarning("Failed to save additional image: {Message}", message);
                    else
                    {
                        _context.ProductImages.Add(new ProductImage
                        {
                            ProductId = product.ProductId,
                            ImageUrl = imageUrl!,
                            SortOrder = product.ProductImages.Count + 1
                        });
                    }
                }
            }

            _context.Products.Update(product);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Product updated: {product.Name} (ID: {product.ProductId})");

            return await GetProductByIdAsync(id) ?? throw new InvalidOperationException("Failed to retrieve updated product");
        }

        public async Task DeleteProductAsync(int id)
        {
            var product = await _context.Products
                .Include(p => p.OrderItems)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null)
                throw new InvalidOperationException("Product not found");

            if (product.OrderItems.Any())
                throw new InvalidOperationException("Cannot delete product with existing orders");

            product.IsDeleted = true;
            product.IsActive = false;
            product.UpdatedAt = DateTime.UtcNow;

            _context.Products.Update(product);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Product deleted: {product.Name} (ID: {product.ProductId})");
        }

        private ProductDto MapToProductDto(Product product)
        {
            return new ProductDto
            {
                ProductId = product.ProductId,
                Name = product.Name,
                Slug = product.Slug,
                ShortDescription = product.ShortDescription,
                FullDescription = product.FullDescription,
                KeyBenefits = product.KeyBenefits,
                Price = product.Price,
                StockQuantity = product.StockQuantity,
                PrimaryImageUrl = product.PrimaryImageUrl,
                IsFeatured = product.IsFeatured,
                IsActive = product.IsActive,
                Category = new CategoryDto
                {
                    CategoryId = product.Category!.CategoryId,
                    Name = product.Category.Name,
                    Slug = product.Category.Slug,
                    Description = product.Category.Description,
                    IsActive = product.Category.IsActive
                },
                ImageUrls = product.ProductImages.Select(pi => pi.ImageUrl).ToList()
            };
        }
    }
}
