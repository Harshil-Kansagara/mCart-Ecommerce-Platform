using MCart.Services.Product.Data.AppDbContext;
using MCart.Services.Product.Data.Entity;
using MCart.Services.Product.Data.Interfaces;
using MCart.Services.Product.Shared.Enums;
using MCart.Services.Product.Shared.Models;

using MongoDB.Driver;

namespace MCart.Services.Product.Data.Repositories
{
    public class ProductRepository(ProductDbContext _context): IProductRepository
    {
        public async Task<PagedResponse<ProductDocument>> GetCatalogAsync(ProductQueryParameters query, CancellationToken ct = default)
        {
            var builder = Builders<ProductDocument>.Filter;
            var filter = builder.Empty;

            if (!string.IsNullOrEmpty(query.Gender))
                filter &= builder.Eq(x => x.Gender, Enum.Parse<Gender>(query.Gender));

            if (!string.IsNullOrEmpty(query.CategoryId))
            {
                var targetCategory = await _context.Categories
                    .Find(c => c.Id == query.CategoryId)
                    .FirstOrDefaultAsync(ct);

                if (targetCategory != null)
                {
                    var subCategoryIds = await _context.Categories
                        .Find(c => c.Path.StartsWith(targetCategory.Path))
                        .Project(c => c.Id)
                        .ToListAsync(ct);

                    filter &= builder.In(x => x.CategoryId, subCategoryIds);
                }
            }

            if (query.MinPrice.HasValue)
                filter &= builder.Gte(x => x.BasePrice, query.MinPrice.Value);

            if (query.MaxPrice.HasValue)
                filter &= builder.Lte(x => x.BasePrice, query.MaxPrice.Value);

            if (query.Filters != null && query.Filters.Any())
            {
                foreach (var attr in query.Filters)
                {
                    filter &= builder.ElemMatch(x => x.Specs,
                        s => s.K == attr.Key && s.V == attr.Value);
                }
            }

            var sort = query.SortBy.ToLower() switch
            {
                "price_asc" => Builders<ProductDocument>.Sort.Ascending(x => x.BasePrice),
                "price_desc" => Builders<ProductDocument>.Sort.Descending(x => x.BasePrice),
                _ => Builders<ProductDocument>.Sort.Descending(x => x.CreatedAt)
            };

            var totalCount = await _context.Products.CountDocumentsAsync(filter, cancellationToken: ct);

            var items = await _context.Products.Find(filter)
                .Sort(sort)
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Limit(query.PageSize)
                .ToListAsync(ct);

            return new PagedResponse<ProductDocument>(items, (int)totalCount, query.PageNumber, query.PageSize);
        }

        public async Task<ProductDocument?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            // Performance Note: Finding by _id is an O(1) operation in MongoDB.
            // We use FirstOrDefaultAsync because a GUID might not exist in the collection.
            return await _context.Products
                                    .Find(x => x.Id == id)
                                    .FirstOrDefaultAsync(ct);
        }

        public async Task<ProductVariantDocument?> GetVariantGroupForProductAsync(Guid productId, CancellationToken ct = default)
        {
            // Find the group document where the ProductIds array contains the requested ID
            return await _context.Variants
                                    .Find(v => v.ProductIds.Contains(productId))
                                    .FirstOrDefaultAsync(ct);
        }

        public async Task<IList<ProductDocument>> GetMultipleByIdsAsync(List<Guid> ids, CancellationToken ct = default)
        {
            return await _context.Products
                .Find(p => ids.Contains(p.Id))
                .ToListAsync(ct);
        }

        public async Task<bool> ExistsBySkuAsync(string sku, CancellationToken ct = default) 
            => await _context.Products.Find(p => p.Sku == sku).AnyAsync(ct);

        public async Task AddAsync(ProductDocument product, IClientSessionHandle session, CancellationToken ct = default)
            => await _context.Products.InsertOneAsync(session, product, cancellationToken: ct);

        public async Task AddOutboxAsync(ProductOutbox outbox, IClientSessionHandle session, CancellationToken ct = default)
            => await _context.Outbox.InsertOneAsync(session, outbox, cancellationToken: ct);

        public async Task UpdateAsync(ProductDocument product, IClientSessionHandle session, CancellationToken ct = default)
            => await _context.Products.ReplaceOneAsync(session, x => x.Id == product.Id, product, cancellationToken: ct);

        public async Task<ProductDocument?> GetBySlugAsync(string slug, CancellationToken ct = default) 
            => await _context.Products.Find(x => x.Slug == slug).FirstOrDefaultAsync(ct);

        public async Task UpdateStatusAsync(Guid id, ProductStatus status, IClientSessionHandle session, CancellationToken ct = default)
        {
            var filter = Builders<ProductDocument>.Filter.Eq(x => x.Id, id);
            var update = Builders<ProductDocument>.Update
                .Set(x => x.Status, status)
                .Set(x => x.UpdatedAt, DateTime.UtcNow)
                .Inc(x => x.Version, 1);

            await _context.Products.UpdateOneAsync(session, filter, update, cancellationToken: ct);
        }

        public async Task<IList<ProductDocument>> GetRandomProductsAsync(int count, CancellationToken ct = default)
            => await _context.Products.Aggregate().Match(p => p.Status == ProductStatus.Active).Sample(count).ToListAsync(ct);
    }
}
