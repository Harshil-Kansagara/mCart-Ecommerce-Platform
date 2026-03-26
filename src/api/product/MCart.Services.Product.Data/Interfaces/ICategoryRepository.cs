using System;
using System.Collections.Generic;
using System.Text;

using MCart.Services.Product.Data.Entity;

namespace MCart.Services.Product.Data.Interfaces
{
    public interface ICategoryRepository
    {
        Task<IEnumerable<CategoryDocument>> GetAllActiveAsync(CancellationToken ct = default);
    }
}
