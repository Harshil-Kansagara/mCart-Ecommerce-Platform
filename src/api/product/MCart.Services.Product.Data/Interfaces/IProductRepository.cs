using MCart.Services.Product.Data.Entity;
using MCart.Services.Product.Shared.Enums;
using MCart.Services.Product.Shared.Models;

using MongoDB.Driver;

namespace MCart.Services.Product.Data.Interfaces
{
    public interface IProductRepository
    {
        Task<PagedResponse<ProductDocument>> GetCatalogAsync(ProductQueryParameters query, CancellationToken ct = default);
        
        Task<ProductDocument?> GetByIdAsync(Guid id, CancellationToken ct = default);
        
        Task<ProductVariantDocument?> GetVariantGroupForProductAsync(Guid productId, CancellationToken ct = default);

        Task<IList<ProductDocument>> GetMultipleByIdsAsync(List<Guid> ids, CancellationToken ct = default);

        Task<bool> ExistsBySkuAsync(string sku, CancellationToken ct = default);
        
        Task AddAsync(ProductDocument product, IClientSessionHandle session, CancellationToken ct = default);
        
        Task AddOutboxAsync(ProductOutbox outbox, IClientSessionHandle session, CancellationToken ct = default);

        Task UpdateAsync(ProductDocument product, IClientSessionHandle session, CancellationToken ct = default);

        Task<ProductDocument?> GetBySlugAsync(string slug, CancellationToken ct = default);

        Task UpdateStatusAsync(Guid id, ProductStatus status, IClientSessionHandle session, CancellationToken ct = default);

        Task<IList<ProductDocument>> GetRandomProductsAsync(int count, CancellationToken ct = default);
    }
}
