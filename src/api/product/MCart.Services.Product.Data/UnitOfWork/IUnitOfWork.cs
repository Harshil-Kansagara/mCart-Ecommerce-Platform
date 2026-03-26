using MongoDB.Driver;

namespace MCart.Services.Product.Data.UnitOfWork
{
    public interface IUnitOfWork : IDisposable
    {
        IClientSessionHandle Session { get; }

        /// <summary>
        /// Begins the transaction asynchronous.
        /// </summary>
        /// <returns></returns>
        Task BeginTransactionAsync(CancellationToken ct = default);

        /// <summary>
        /// Commits the asynchronous.
        /// </summary>
        /// <returns></returns>
        Task CommitAsync(CancellationToken ct = default);

        Task AbortAsync(CancellationToken ct = default);
    }
}
