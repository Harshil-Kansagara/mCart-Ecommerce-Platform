using System.Diagnostics;

using DnsClient.Internal;

using MCart.Services.Product.Data.Entity;
using MCart.Services.Product.Data.Interfaces;
using MCart.Services.Product.DTOs;
using MCart.Services.Product.DTOs.Response;
using MCart.Services.Product.Services.Interfaces;
using MCart.Services.Product.Services.Telemetry;
using MCart.Services.Product.Utils.Cache;

using Microsoft.Extensions.Logging;

namespace MCart.Services.Product.Services
{
    public class CategoryService(ICategoryRepository categoryRepository,
                                 ICacheService cacheService,
                                 ILogger<CategoryService> logger,
                                 ProductInstrumentation instrumentation) : ICategoryService
    {
        private const string CategoryTreeCacheKey = "catalog:category_tree";

        public async Task<ServiceResult<List<CategoryResponseDto>>> GetFullTreeAsync()
        {
            using var activity = instrumentation.ActivitySource.StartActivity("CategoryService.GetFullTree");

            // 1. Try to get from Redis Cache (The Fast Path)
            var cachedTree = await cacheService.GetAsync<List<CategoryResponseDto>>(CategoryTreeCacheKey);
            if (cachedTree != null && cachedTree.Count > 0)
            {
                activity?.SetTag("cache.hit", true);
                logger.LogInformation("Category tree retrieved from cache.");
                return ServiceResult<List<CategoryResponseDto>>.Success(cachedTree);
            }

            activity?.SetTag("cache.hit", false);

            // 2. Cache Miss: Fetch from MongoDB
            var flatCategories = await categoryRepository.GetAllActiveAsync();

            // 3. Build the Recursive Tree (Industrial Algorithm)
            var tree = BuildTree(flatCategories);

            // 4. Warm the Cache (TTL: 24 Hours)
            await cacheService.SetAsync(CategoryTreeCacheKey, tree, TimeSpan.FromHours(24));

            return ServiceResult<List<CategoryResponseDto>>.Success(tree);
        }

        private List<CategoryResponseDto> BuildTree(IEnumerable<CategoryDocument> flatList)
        {
            // 1. Log the count to debug. If this says '2', your Repository is the problem.
            logger.LogInformation("Building tree from {Count} flat categories", flatList.Count());

            // 2. Use StringComparer.OrdinalIgnoreCase to prevent 'Men' vs 'men' bugs
            var categoryMap = flatList.Select(c => new CategoryResponseDto(
                c.Id, c.Name, c.Slug, c.Path, c.Level, new List<CategoryResponseDto>()
            )).ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);

            var rootNodes = new List<CategoryResponseDto>();

            foreach (var category in flatList)
            {
                var currentDto = categoryMap[category.Id];

                // 3. Root check
                if (string.IsNullOrWhiteSpace(category.ParentId) ||
                    category.ParentId.Equals("root", StringComparison.OrdinalIgnoreCase))
                {
                    rootNodes.Add(currentDto);
                }
                else
                {
                    // 4. Case-insensitive lookup for the parent
                    if (categoryMap.TryGetValue(category.ParentId, out var parentDto))
                    {
                        parentDto.Children.Add(currentDto);
                    }
                    else
                    {
                        logger.LogWarning("Orphan category detected: {Id} points to missing parent {ParentId}",
                            category.Id, category.ParentId);
                    }
                }
            }

            return rootNodes;
        }
    }
}
