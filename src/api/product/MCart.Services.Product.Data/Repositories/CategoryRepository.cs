using MCart.Services.Product.Data.AppDbContext;
using MCart.Services.Product.Data.Entity;
using MCart.Services.Product.Data.Interfaces;

using MongoDB.Driver;

namespace MCart.Services.Product.Data.Repositories
{
    public class CategoryRepository(ProductDbContext productDbContext) : ICategoryRepository
    {
        public async Task<IEnumerable<CategoryDocument>> GetAllActiveAsync(CancellationToken ct = default)
        {
            // Fetch all categories that are active, sorted by Level and Name
            return await productDbContext.Categories
                                        .Find(c => c.IsActive)
                                        .ToListAsync(ct);
        }
    }
}
