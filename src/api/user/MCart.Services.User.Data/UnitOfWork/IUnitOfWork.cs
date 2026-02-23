using System;
using System.Collections.Generic;
using System.Text;

namespace MCart.Services.User.Data.UnitOfWork
{
    public interface IUnitOfWork : IDisposable
    {
        /// <summary>
        /// Begins the transaction asynchronous.
        /// </summary>
        /// <returns></returns>
        Task BeginTransactionAsync();
        /// <summary>
        /// Commits the asynchronous.
        /// </summary>
        /// <returns></returns>
        Task CommitAsync();
        /// <summary>
        /// Rollbacks the asynchronous.
        /// </summary>
        /// <returns></returns>
        Task RollbackAsync();

        /// <summary>
        /// Excecutes the with retry asynchronous.
        /// </summary>
        /// <param name="operation">The operation.</param>
        /// <returns></returns>
        Task ExecuteWithRetryAsync(Func<Task> operation);

        /// <summary>
        /// Executes the with retry asynchronous.
        /// </summary>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <param name="operation">The operation.</param>
        /// <returns></returns>
        Task<TResult> ExecuteWithRetryAsync<TResult>(Func<Task<TResult>> operation);
    }
}
