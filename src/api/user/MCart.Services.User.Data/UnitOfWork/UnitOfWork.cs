using MCart.Services.User.Data.AppDbContext;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace MCart.Services.User.Data.UnitOfWork
{
    public class UnitOfWork : IUnitOfWork
    {
        // To detect redundant calls
        private bool _disposedValue;

        /// <summary>
        /// The database context
        /// </summary>
        private readonly UserDbContext _dbContext;
        /// <summary>
        /// The transaction
        /// </summary>
        private IDbContextTransaction? _transaction;

        /// <summary>
        /// Initializes a new instance of the <see cref="UnitOfWork"/> class.
        /// </summary>
        /// <param name="dbContext">The database context.</param>
        public UnitOfWork(UserDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>
        /// Finalizes an instance of the <see cref="UnitOfWork"/> class.
        /// </summary>
        ~UnitOfWork() => Dispose(false);

        /// <summary>
        /// Begins the transaction asynchronous.
        /// </summary>
        public async Task BeginTransactionAsync()
        {
            if (_transaction != null)
            {
                throw new InvalidOperationException("A transaction is already in progress.");
            }

            _transaction = await _dbContext.Database.BeginTransactionAsync();
        }

        /// <summary>
        /// Commits the asynchronous.
        /// </summary>
        public async Task CommitAsync()
        {
            if (_transaction != null)
            {
                await _transaction.CommitAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
                //Clear the cache once transaction is completed
                _dbContext.ChangeTracker.Clear();
            }
        }

        /// <summary>
        /// Rollbacks the asynchronous.
        /// </summary>
        public async Task RollbackAsync()
        {
            if (_transaction != null)
            {
                await _transaction.RollbackAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        /// <summary>
        /// Executes the with retry asynchronous.
        /// </summary>
        /// <param name="operation">The operation.</param>
        public async Task ExecuteWithRetryAsync(Func<Task> operation)
        {
            var strategy = _dbContext.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                // We ensure that BeginTransactionAsync is called within the strategy's scope.
                // This allows the strategy to manage retries of the entire transactional block.
                await BeginTransactionAsync(); // This will now just call _dbContext.Database.BeginTransactionAsync()

                try
                {
                    await operation(); // Execute the actual business logic

                    await CommitAsync();
                }
                catch (Exception)
                {
                    await RollbackAsync();
                    throw; // Re-throw to propagate the original exception
                }
            });
        }

        /// <summary>
        /// Executes the with retry asynchronous.
        /// </summary>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <param name="operation">The operation.</param>
        /// <returns></returns>
        public async Task<TResult> ExecuteWithRetryAsync<TResult>(Func<Task<TResult>> operation)
        {
            var strategy = _dbContext.Database.CreateExecutionStrategy();
            TResult result = default!; // Initialize with default value for TResult

            await strategy.ExecuteAsync(async () =>
            {
                // We ensure that BeginTransactionAsync is called within the strategy's scope.
                // This allows the strategy to manage retries of the entire transactional block.
                await BeginTransactionAsync(); // This will now just call _dbContext.Database.BeginTransactionAsync()

                try
                {
                    result = await operation(); // Execute the actual business logic

                    await CommitAsync();
                }
                catch (Exception)
                {
                    await RollbackAsync();
                    throw; // Re-throw to propagate the original exception
                }
            });
            return result;
        }

        /// <summary>
        /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
        /// </summary>
        // Public implementation of Dispose pattern callable by consumers.
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        // Protected implementation of Dispose pattern.
        /// <summary>
        /// Releases unmanaged and - optionally - managed resources.
        /// </summary>
        /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposedValue)
            {
                if (disposing)
                {
                    _transaction?.Dispose();
                    _transaction = null;
                }

                _disposedValue = true;
            }
        }
    }
}
