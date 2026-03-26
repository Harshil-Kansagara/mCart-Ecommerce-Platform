using System;

using DnsClient.Internal;

using MCart.Services.Product.Data.AppDbContext;
using MCart.Services.Product.Data.Entity;

using Microsoft.Extensions.Logging;

using MongoDB.Driver;

namespace MCart.Services.Product.Data.Indexes
{
    public class MongoIndexInitializer : IIndexInitializer
    {
        private readonly ILogger<MongoIndexInitializer> _logger;
        private readonly ProductDbContext _productDbContext;

        public MongoIndexInitializer(ProductDbContext context, 
                                     ILogger<MongoIndexInitializer> logger)
        {
            _logger = logger;
            _productDbContext = context;
        }

        public async Task InitializeIndexesAsync(CancellationToken ct)
        {
            _logger.LogInformation("Checking and creating MongoDB indexes for MCart...");

            try
            {
                // 1. Unique SKU index
                await _productDbContext.Products.Indexes.CreateOneAsync(
                    new CreateIndexModel<ProductDocument>(
                        Builders<ProductDocument>.IndexKeys.Ascending(x => x.Sku),
                        new CreateIndexOptions { Unique = true, Name = "UI_Product_Sku" }),
                    cancellationToken: ct);

                // 2. Multikey Index for Attribute Pattern
                await _productDbContext.Products.Indexes.CreateOneAsync(
                    new CreateIndexModel<ProductDocument>(
                        Builders<ProductDocument>.IndexKeys.Combine(
                            Builders<ProductDocument>.IndexKeys.Ascending("specs.k"),
                            Builders<ProductDocument>.IndexKeys.Ascending("specs.v")
                        ),
                        new CreateIndexOptions { Name = "IX_Product_Attributes" }),
                    cancellationToken: ct);

                // 3. Unique Index on Slug for O(1) lookups and SEO integrity
                await _productDbContext.Products.Indexes.CreateOneAsync(
                    new CreateIndexModel<ProductDocument>(
                        Builders<ProductDocument>.IndexKeys.Ascending(x => x.Slug),
                        new CreateIndexOptions { Unique = true, Name = "UI_Product_Slug" }),
                    cancellationToken: ct);

                _logger.LogInformation("MongoDB indexes initialized successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Failed to initialize MongoDB indexes. Application might perform poorly.");
                throw; // Fail-fast: GKE will see this and restart the pod
            }
        }
    }
}
