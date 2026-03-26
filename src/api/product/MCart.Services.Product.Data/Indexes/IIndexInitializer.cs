using System;
using System.Collections.Generic;
using System.Text;

namespace MCart.Services.Product.Data.Indexes
{
    public interface IIndexInitializer
    {
        Task InitializeIndexesAsync(CancellationToken ct = default);
    }
}
