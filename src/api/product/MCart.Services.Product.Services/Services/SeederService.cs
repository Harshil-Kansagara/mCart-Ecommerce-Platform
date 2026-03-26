using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

using CsvHelper;
using CsvHelper.Configuration;

using MCart.Services.Product.Data.AppDbContext;
using MCart.Services.Product.Data.Entity;
using MCart.Services.Product.Data.UnitOfWork;
using MCart.Services.Product.DTOs;
using MCart.Services.Product.Services.Telemetry;
using MCart.Services.Product.Shared.Enums;

using Microsoft.Extensions.Logging;

using MongoDB.Driver;

using Slugify;

namespace MCart.Services.Product.Services
{
    public class SeederService(
            ProductDbContext dbContext,
            IUnitOfWork unitOfWork,
            ProductInstrumentation instrumentation,
            ILogger<SeederService> logger
        )
    {
        private readonly SlugHelper _slugger = new();

        public async Task SeedFromCsvAsync(string csvPath)
        {
            var count = await dbContext.Products.CountDocumentsAsync(_ => true);
            if (count > 0)
            {
                logger.LogInformation("Database already contains {Count} items. Skipping seed.", count);
                return;
            }

            using var activity = instrumentation.ActivitySource.StartActivity("Seeder.ExecuteETL");
            logger.LogInformation("Starting Industrial Data Seeding from: {Path}", csvPath);

            // 1. Parse CSV
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                BadDataFound = null,
                MissingFieldFound = null,
                Escape = '"'
            };
            using var reader = new StreamReader(csvPath);
            using var csv = new CsvReader(reader, config);
            var rows = csv.GetRecords<SeedDatasetDto>()
                .Where(r => r.gender == "Men" || r.gender == "Women")
                .ToList();

            logger.LogInformation("Parsed {Count} valid rows matching SRS Gender scope.", rows.Count);

            // 2. Start Transactional Session
            await unitOfWork.BeginTransactionAsync();

            try
            {
                // PHASE 1: SEED CATEGORIES (Materialized Path)
                var categoryMap = await SeedCategoriesAsync(rows);

                // PHASE 2 & 3: SEED PRODUCTS & OUTBOX (Atomic)
                var createdProducts = await SeedProductsAndOutboxAsync(rows, categoryMap);

                // PHASE 4: SEED VARIANTS
                await SeedVariantsAsync(rows, createdProducts);

                await unitOfWork.CommitAsync();
                logger.LogInformation("Industrial Seeding Completed Successfully.");
            }
            catch (Exception ex)
            {
                await unitOfWork.AbortAsync();
                logger.LogCritical(ex, "Seeding Failed. Database rolled back.");
                activity?.AddException(ex);
                throw;
            }
        }


        private async Task<Dictionary<string, string>> SeedCategoriesAsync(List<SeedDatasetDto> rows)
        {
            var categoryMap = new Dictionary<string, string>();

            // 1. Get unique triples: Gender -> Master -> Sub
            var uniquePaths = rows.Select(r => new { r.gender, r.masterCategory, r.subCategory }).Distinct();

            foreach (var p in uniquePaths)
            {
                // STEP A: Ensure Level 0 (Gender) exists - e.g., "Men"
                await EnsureCategoryExists(p.gender, "root", $",{p.gender},", 0);

                // STEP B: Ensure Level 1 (Master) exists - e.g., "Men-Apparel"
                var masterId = _slugger.GenerateSlug($"{p.gender}-{p.masterCategory}");
                await EnsureCategoryExists(p.masterCategory, p.gender, $",{p.gender},{p.masterCategory},", 1, masterId);

                // STEP C: Ensure Level 2 (Sub) exists - e.g., "Men-Apparel-Topwear"
                var subId = _slugger.GenerateSlug($"{p.gender}-{p.masterCategory}-{p.subCategory}");
                await EnsureCategoryExists(p.subCategory, masterId, $",{p.gender},{p.masterCategory},{p.subCategory},", 2, subId);

                // Map for product linking
                categoryMap[$"{p.gender}{p.subCategory}"] = subId;
            }
            return categoryMap;
        }

        private async Task EnsureCategoryExists(string name, string parentId, string path, int level, string? customId = null)
        {
            var id = customId ?? _slugger.GenerateSlug(name);
            var doc = new CategoryDocument
            {
                Id = id,
                Name = name,
                Slug = _slugger.GenerateSlug(name),
                ParentId = parentId,
                Path = path,
                Level = level
            };
            // Upsert ensures we don't create duplicates of "Men" or "Apparel"
            await dbContext.Categories.ReplaceOneAsync(x => x.Id == id, doc, new ReplaceOptions { IsUpsert = true });
        }

        private async Task<IList<ProductDocument>> SeedProductsAndOutboxAsync(List<SeedDatasetDto> rows, Dictionary<string, string> categoryMap)
        {
            using var span = instrumentation.ActivitySource.StartActivity("Seeder.ProductsAndOutbox");
            var productDocs = new List<ProductDocument>();
            var outboxEntries = new List<ProductOutbox>();

            foreach (var row in rows)
            {
                var gender = Enum.Parse<Gender>(row.gender);
                var catId = categoryMap[$"{row.gender}{row.subCategory}"];
                var primaryImagePath = $"/assets/products/{row.id}.jpg";

                // A. Create Product (Attribute Pattern)
                var product = new ProductDocument
                {
                    Id = Guid.NewGuid(),
                    Sku = row.id,
                    Title = row.productDisplayName,
                    Gender = gender,
                    CategoryId = catId,
                    BasePrice = new Random().Next(1500, 5000), // Randomized price in cents
                    CreatedAt = DateTime.UtcNow,
                    Status = ProductStatus.Active,
                    ThumbnailUrl = primaryImagePath, // Relative path for CDN
                    Specs = new List<ProductAttribute> {
                        new("Color", row.baseColour),
                        new("Season", row.season),
                        new("Year", row.year),
                        new("Usage", row.usage),
                        new("Type", row.articleType)
                    },
                    ImageUrls = new List<string> { primaryImagePath },
                    Slug = _slugger.GenerateSlug($"{row.productDisplayName}-{row.id}")
                };

                // B. Create Outbox Entry (CQRS Sync)
                var outbox = new ProductOutbox
                {
                    Id = Guid.NewGuid(),
                    AggregateId = product.Sku,
                    EventType = "Product.Created",
                    Payload = JsonSerializer.Serialize(product),
                    CreatedAt = DateTime.UtcNow
                };

                productDocs.Add(product);
                outboxEntries.Add(outbox);

                // Telemetry
                instrumentation.ProductCreatedCounter.Add(1, new TagList { { "gender", row.gender } });
            }

            // Bulk Insert
            await dbContext.Products.InsertManyAsync(unitOfWork.Session, productDocs);
            await dbContext.Outbox.InsertManyAsync(unitOfWork.Session, outboxEntries);

            return productDocs;
        }

        private async Task SeedVariantsAsync(IList<SeedDatasetDto> rows, IList<ProductDocument> seededProducts)
        {
            using var activity = instrumentation.ActivitySource.StartActivity("Seeder.ProcessVariants");
            logger.LogInformation("Generating variant groups using Optimized Design Keys...");

            var skuToIdMap = seededProducts.ToDictionary(p => p.Sku, p => p.Id);

            var styleGroups = rows.GroupBy(r =>
            {
                string type = r.articleType?.ToLower() ?? "item";
                string gender = r.gender?.ToLower() ?? "unisex";

                string color = r.baseColour ?? "";
                string modelName = string.IsNullOrEmpty(color)
                    ? r.productDisplayName
                    : r.productDisplayName.Replace(color, "", StringComparison.OrdinalIgnoreCase);

                return new
                {
                    Type = type,
                    Gender = gender,
                    Model = modelName.Trim().ToLower()
                };
            })
            .Where(g => g.Count() > 1)
            .ToList();

            var variantDocs = new List<ProductVariantDocument>();

            foreach (var group in styleGroups)
            {
                var internalProductIds = group
                    .Select(r => skuToIdMap.TryGetValue(r.id, out var guid) ? guid : Guid.Empty)
                    .Where(id => id != Guid.Empty)
                    .ToList();

                if (internalProductIds.Count <= 1) continue;

                var uniqueColors = group.Select(r => r.baseColour).Distinct().Count();
                var axes = new List<string>();
                if (uniqueColors > 1) axes.Add("Color");

                var firstItem = group.First();
                var variantGroup = new ProductVariantDocument
                {
                    Id = Guid.NewGuid(),
                    GroupTitle = $"{firstItem.gender} {firstItem.articleType} - {group.Key.Model}",
                    VariantAxes = axes,
                    ProductIds = internalProductIds,
                    CreatedAt = DateTime.UtcNow
                };

                variantDocs.Add(variantGroup);
            }

            if (variantDocs.Any())
            {
                const int pageSize = 1000;
                for (int i = 0; i < variantDocs.Count; i += pageSize)
                {
                    var chunk = variantDocs.Skip(i).Take(pageSize).ToList();
                    await dbContext.Variants.InsertManyAsync(unitOfWork.Session, chunk);
                }

                logger.LogInformation("Successfully established {Count} variant groups.", variantDocs.Count);
                activity?.SetTag("variants.group_count", variantDocs.Count);
            }
        }
    }
}
