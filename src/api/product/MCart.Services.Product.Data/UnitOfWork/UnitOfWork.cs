using MCart.Services.Product.Shared.Mongo;

using Microsoft.Extensions.Options;

using MongoDB.Driver;

namespace MCart.Services.Product.Data.UnitOfWork
{
    public sealed class UnitOfWork : IUnitOfWork
    {
        private readonly IMongoClient _client;
        public IClientSessionHandle Session {  get; private set; }
        private readonly IOptions<MongoOptions> _options;

        public UnitOfWork(IMongoClient client, IOptions<MongoOptions> options)
        {
            _client = client;
            _options = options;
        }

        public async Task BeginTransactionAsync(CancellationToken ct = default)
        {
            Session = await _client.StartSessionAsync(cancellationToken: ct);

            if (_options.Value.UseTransactions)
            {
                Session.StartTransaction();
            }
        }

        public async Task CommitAsync(CancellationToken ct = default)
        {
            if (_options.Value.UseTransactions && Session.IsInTransaction)
            {
                await Session.CommitTransactionAsync(ct);
            }
            Session.Dispose();
        }

        public async Task AbortAsync(CancellationToken ct = default)
        {
            await Session.AbortTransactionAsync(ct);
            Session.Dispose();
        }

        /// <summary>
        /// Finalizes an instance of the <see cref="UnitOfWork"/> class.
        /// </summary>
        ~UnitOfWork() => Dispose();

        /// <summary>
        /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
        /// </summary>
        // Public implementation of Dispose pattern callable by consumers.
        public void Dispose()
        {
            Session?.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
