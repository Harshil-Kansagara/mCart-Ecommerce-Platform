using System.Diagnostics;
using System.Text.Json;

using MCart.Services.Product.Data.Entity;
using MCart.Services.Product.Data.Interfaces;
using MCart.Services.Product.Data.UnitOfWork;
using MCart.Services.Product.DTOs;
using MCart.Services.Product.DTOs.Request;
using MCart.Services.Product.DTOs.Response;
using MCart.Services.Product.Services.Interfaces;
using MCart.Services.Product.Services.Telemetry;
using MCart.Services.Product.Shared.Enums;
using MCart.Services.Product.Shared.Models;
using MCart.Services.Product.Utils.Cache;

using Microsoft.Extensions.Logging;

using OpenTelemetry.Trace;

namespace MCart.Services.Product.Services
{
    public class ProductService(IProductRepository _productRepository,
                                ProductInstrumentation _instrumentation,
                                ILogger<ProductService> _logger,
                                ICacheService _cacheService,
                                IUnitOfWork _unitOfWork) : IProductService
    {
        private const string PopularProductsCacheKey = "catalog:popular";

        public async Task<ServiceResult<PagedResponse<ProductResponseDto>>> GetCatalogAsync(ProductQueryParameters query)
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("ProductService.GetCatalog");
            activity?.SetTag("query.gender", query.Gender);

            try
            {
                var pagedData = await _productRepository.GetCatalogAsync(query);

                // Map Documents to DTOs
                var dtos = pagedData.Items.Select(p => new ProductResponseDto(
                    p.Id,
                    p.Sku,
                    p.Title,
                    p.Gender.ToString(),
                    p.BasePrice,
                    p.ThumbnailUrl,
                    p.ImageUrls.ToList(),
                    p.Specs.Select(s => new ProductAttributeDto(s.K, s.V)).ToList(),
                    p.Status.ToString(),
                    p.Version
                ));

                var response = new PagedResponse<ProductResponseDto>(
                    dtos,
                    pagedData.TotalCount,
                    pagedData.PageNumber,
                    pagedData.PageSize);

                activity?.SetTag("result.count", response.Items.Count());
                return ServiceResult<PagedResponse<ProductResponseDto>>.Success(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching product catalog.");
                activity?.AddException(ex);
                return ServiceResult<PagedResponse<ProductResponseDto>>.Failure("Internal Error", ServiceResultType.InternalError);
            }
        }

        public async Task<ServiceResult<ProductDetailResponseDto>> GetProductByIdAsync(Guid id)
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("ProductService.GetDetailed");
            activity?.SetTag("product.id", id);

            string cacheKey = $"catalog:detail:{id}";

            // 1. FAST PATH: Check Redis
            var cachedData = await _cacheService.GetAsync<ProductDetailResponseDto>(cacheKey);
            if (cachedData != null)
            {
                activity?.SetTag("cache.hit", true);
                return ServiceResult<ProductDetailResponseDto>.Success(cachedData);
            }

            activity?.SetTag("cache.hit", false);

            // 2. DB PATH: Fetch Main Product
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null) return ServiceResult<ProductDetailResponseDto>.Failure("Not Found", ServiceResultType.NotFound);

            // 3. VARIANT LOGIC: Fetch related SKUs in the same Style Group
            var variantGroup = await _productRepository.GetVariantGroupForProductAsync(id);
            var variantDtos = new List<VariantSummaryDto>();

            if (variantGroup != null)
            {
                // Fetch sibling products to get their thumbnails and colors
                var siblings = await _productRepository.GetMultipleByIdsAsync(variantGroup.ProductIds.ToList());

                variantDtos = siblings.Where(x => x.Id != id)
                                        .Take(8)
                                        .Select(s => {
                                            var color = s.Specs.FirstOrDefault(attr => attr.K == "Color")?.V ?? "Other";
                                            return new VariantSummaryDto(s.Id, s.Sku, s.ThumbnailUrl, color);
                                        })
                                        .ToList();
            }

            // 4. MAP TO FINAL DTO
            var mainProductDto = MapToResponseDto(product); // Your existing mapping logic
            var response = new ProductDetailResponseDto(mainProductDto, variantDtos);

            // 5. WARM CACHE: Store for 10 minutes (Optimal for Flash Sales)
            await _cacheService.SetAsync(cacheKey, response, TimeSpan.FromMinutes(10));

            return ServiceResult<ProductDetailResponseDto>.Success(response);
        }

        public async Task<ServiceResult<Guid>> CreateProductAsync(CreateProductRequestDto dto)
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("ProductService.Create");
            activity?.SetTag("product.sku", dto.Sku);

            // 1. Fail-Fast: Check for Duplicate SKU
            if (await _productRepository.ExistsBySkuAsync(dto.Sku))
            {
                _logger.LogWarning("Create failed: SKU {Sku} already exists.", dto.Sku);
                return ServiceResult<Guid>.Failure("A product with this SKU already exists.", ServiceResultType.Conflict);
            }

            // 2. Start Atomic Transaction (Unit of Work)
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                var productId = Guid.NewGuid();

                // 3. Map DTO to Document (Attribute Pattern)
                var product = new ProductDocument
                {
                    Id = productId,
                    Sku = dto.Sku,
                    Title = dto.Title,
                    Gender = Enum.Parse<Gender>(dto.Gender),
                    CategoryId = dto.CategoryId,
                    BasePrice = dto.BasePrice,
                    ThumbnailUrl = $"/assets/products/{dto.Sku}.jpg", // Standard path for CDN
                    Specs = dto.Specs.Select(s => new ProductAttribute(s.K, s.V)).ToList(),
                    ImageUrls = dto.ImageUrls.ToList(),
                    Status = ProductStatus.Active,
                    CreatedAt = DateTime.UtcNow,
                    Version = 1 // Initial Version
                };

                // 4. Persistence: Insert Product
                await _productRepository.AddAsync(product, _unitOfWork.Session);

                // 5. Transactional Outbox: Stage Sync Event for Elasticsearch
                var outboxEvent = new ProductOutbox
                {
                    Id = Guid.NewGuid(),
                    AggregateId = product.Sku,
                    EventType = "Product.Created",
                    // We serialize the whole product so the Search Worker doesn't have to call the DB
                    Payload = JsonSerializer.Serialize(product),
                    CreatedAt = DateTime.UtcNow,
                    Processed = false
                };
                await _productRepository.AddOutboxAsync(outboxEvent, _unitOfWork.Session);

                // 6. Commit All Changes
                await _unitOfWork.CommitAsync();

                // 7. Record Business Metric
                _instrumentation.ProductCreatedCounter.Add(1, new TagList { { "category", product.CategoryId } });

                _logger.LogInformation("Product {Sku} created successfully with ID {Id}", dto.Sku, productId);
                return ServiceResult<Guid>.Created(productId);
            }
            catch (Exception ex)
            {
                // Atomic Rollback
                await _unitOfWork.AbortAsync();
                _logger.LogError(ex, "Critical failure during product creation for SKU {Sku}", dto.Sku);
                activity?.AddException(ex);
                return ServiceResult<Guid>.Failure("Internal database error.", ServiceResultType.InternalError);
            }
        }

        public async Task<ServiceResult<bool>> UpdateProductAsync(UpdateProductRequestDto dto)
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("ProductService.Update");
            activity?.SetTag("product.id", dto.Id);

            // 1. Start Atomic Transaction
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                // 2. Fetch current state
                var existingProduct = await _productRepository.GetByIdAsync(dto.Id, default);
                if (existingProduct == null)
                {
                    return ServiceResult<bool>.Failure("Product not found.", ServiceResultType.NotFound);
                }

                // 3. OPTIMISTIC LOCKING CHECK (Senior Architect Detail)
                if (existingProduct.Version != dto.Version)
                {
                    _logger.LogWarning("Concurrency conflict for Product {Id}. DB Version: {DbV}, DTO Version: {DtoV}",
                        dto.Id, existingProduct.Version, dto.Version);
                    return ServiceResult<bool>.Failure("The product was modified by another administrator. Please refresh.", ServiceResultType.Conflict);
                }

                // 4. Update fields
                existingProduct.Title = dto.Title;
                existingProduct.BasePrice = dto.BasePrice;
                existingProduct.Status = Enum.Parse<ProductStatus>(dto.Status);
                existingProduct.Specs = dto.Specs.Select(s => new ProductAttribute(s.K, s.V)).ToList();
                existingProduct.ImageUrls = dto.ImageUrls.ToList();
                existingProduct.UpdatedAt = DateTime.UtcNow;

                // Increment version for the next update
                existingProduct.Version++;

                // 5. Persistence: Update Product
                await _productRepository.UpdateAsync(existingProduct, _unitOfWork.Session);

                // 6. Transactional Outbox: Notify Search Engine of the change
                var outboxEvent = new ProductOutbox
                {
                    Id = Guid.NewGuid(),
                    AggregateId = existingProduct.Sku,
                    EventType = "Product.Updated",
                    Payload = JsonSerializer.Serialize(existingProduct),
                    CreatedAt = DateTime.UtcNow
                };
                await _productRepository.AddOutboxAsync(outboxEvent, _unitOfWork.Session);

                // 7. Atomic Commit
                await _unitOfWork.CommitAsync();

                _logger.LogInformation("Product {Id} updated to Version {Version}", dto.Id, existingProduct.Version);
                return ServiceResult<bool>.Success(true);
            }
            catch (Exception ex)
            {
                await _unitOfWork.AbortAsync();
                _logger.LogError(ex, "Failed to update product {Id}", dto.Id);
                activity?.AddException(ex);
                return ServiceResult<bool>.Failure("Internal Server Error", ServiceResultType.InternalError);
            }
        }

        public async Task<ServiceResult<ProductDetailResponseDto>> GetProductBySlugAsync(string slug)
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("ProductService.GetBySlug");
            activity?.SetTag("product.slug", slug);

            string cacheKey = $"catalog:slug:{slug}";

            // 1. FAST PATH: Check Redis Cache-Aside
            var cachedData = await _cacheService.GetAsync<ProductDetailResponseDto>(cacheKey);
            if (cachedData != null)
            {
                activity?.SetTag("cache.hit", true);
                return ServiceResult<ProductDetailResponseDto>.Success(cachedData);
            }

            // 2. DB PATH: Fetch by slug
            var product = await _productRepository.GetBySlugAsync(slug);
            if (product == null)
            {
                activity?.SetStatus(ActivityStatusCode.Error, "Slug not found");
                return ServiceResult<ProductDetailResponseDto>.Failure("Product not found.", ServiceResultType.NotFound);
            }

            // 3. VARIANT LOGIC: Reuse the same logic from GetById (Fetch sibling SKUs)
            var variantGroup = await _productRepository.GetVariantGroupForProductAsync(product.Id);
            var variantDtos = new List<VariantSummaryDto>();

            if (variantGroup != null)
            {
                var siblings = await _productRepository.GetMultipleByIdsAsync(variantGroup.ProductIds.ToList());
                foreach (var s in siblings.Where(x => x.Id != product.Id))
                {
                    var axisValue = s.Specs.FirstOrDefault(attr => variantGroup.VariantAxes.Contains(attr.K))?.V ?? "N/A";
                    variantDtos.Add(new VariantSummaryDto(s.Id, s.Sku, s.ThumbnailUrl, axisValue));
                }
            }

            // 4. MAP & WARM CACHE
            var mainProductDto = MapToResponseDto(product);
            var response = new ProductDetailResponseDto(mainProductDto, variantDtos);

            await _cacheService.SetAsync(cacheKey, response, TimeSpan.FromMinutes(15));

            _logger.LogInformation("Product resolved by slug: {Slug}", slug);
            return ServiceResult<ProductDetailResponseDto>.Success(response);
        }

        public async Task<ServiceResult<bool>> DeleteProductAsync(Guid id)
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("ProductService.Delete");
            activity?.SetTag("product.id", id);

            // 1. Start Atomic Transaction
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                // 2. Fetch current state to get the Slug (needed for cache cleanup)
                var product = await _productRepository.GetByIdAsync(id);
                if (product == null) return ServiceResult<bool>.Failure("Not Found", ServiceResultType.NotFound);

                // 3. Logic: Transition to Discontinued (Soft Delete)
                await _productRepository.UpdateStatusAsync(id, ProductStatus.Discontinued, _unitOfWork.Session);

                // 4. TRANSACTIONAL OUTBOX: Notify Search Engine to remove the item
                var outboxEvent = new ProductOutbox
                {
                    Id = Guid.NewGuid(),
                    AggregateId = product.Sku,
                    EventType = "Product.Deleted", // Search Worker will handle the 'Delete' from Elasticsearch
                    Payload = JsonSerializer.Serialize(new { product.Id, product.Sku }),
                    CreatedAt = DateTime.UtcNow
                };
                await _productRepository.AddOutboxAsync(outboxEvent, _unitOfWork.Session);

                // 5. CACHE INVALIDATION: Kill the "Fast Path"
                // We delete from Redis so the Customer app doesn't show old data
                await _cacheService.RemoveAsync($"catalog:detail:{id}");
                await _cacheService.RemoveAsync($"catalog:slug:{product.Slug}");

                // 6. Atomic Commit
                await _unitOfWork.CommitAsync();

                _logger.LogInformation("Product {Sku} (ID: {Id}) marked as Discontinued.", product.Sku, id);
                return ServiceResult<bool>.Success(true);
            }
            catch (Exception ex)
            {
                await _unitOfWork.AbortAsync();
                _logger.LogError(ex, "Failed to discontinue product {Id}", id);
                activity?.AddException(ex);
                return ServiceResult<bool>.Failure("Internal Server Error", ServiceResultType.InternalError);
            }
        }

        public async Task<ServiceResult<List<ProductResponseDto>>> GetPopularProductsAsync()
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("ProductService.GetPopular");

            // 1. FAST PATH: Check Redis
            var cachedPopular = await _cacheService.GetAsync<List<ProductResponseDto>>(PopularProductsCacheKey);
            if (cachedPopular != null)
            {
                activity?.SetTag("cache.hit", true);
                return ServiceResult<List<ProductResponseDto>>.Success(cachedPopular);
            }

            activity?.SetTag("cache.hit", false);

            // 2. SIMULATION: Fetch 10 random products from MongoDB
            var products = await _productRepository.GetRandomProductsAsync(6);

            // 3. MAP TO DTOs
            var response = products.Select(MapToResponseDto).ToList();

            // 4. WARM CACHE: Short TTL (1 hour) for the demo
            // This is the slot the Analytic Worker will eventually occupy
            await _cacheService.SetAsync(PopularProductsCacheKey, response, TimeSpan.FromHours(1));

            _logger.LogInformation("Warming 'Most Popular' cache with {Count} items.", response.Count);
            return ServiceResult<List<ProductResponseDto>>.Success(response);
        }

        #region Private methods
        private static ProductResponseDto MapToResponseDto(ProductDocument product)
        {
            // High-Performance Manual Mapping
            return new ProductResponseDto(
                Id: product.Id,
                Sku: product.Sku,
                Title: product.Title,
                Gender: product.Gender.ToString(), // Convert Enum to String for FE
                Price: product.BasePrice,
                ThumbnailUrl: product.ThumbnailUrl,
                ImageUrls: product.ImageUrls.ToList(),

                // Mapping the Attribute Pattern (Specs)
                Specs: product.Specs.Select(s => new ProductAttributeDto(s.K, s.V)).ToList(),

                Status: product.Status.ToString(),
                Version: product.Version
            );
        }
        #endregion
    }
}
