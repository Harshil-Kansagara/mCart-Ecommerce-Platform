
namespace MCart.Services.Product.Utils.Cache
{
    public interface ICacheService
    {
        Task<bool> SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken ct = default);

        Task<T?> GetAsync<T>(string key, CancellationToken ct = default);

        Task<bool> RemoveAsync(string key, CancellationToken ct = default);

        Task SetListAsync<T>(string key, T value, CancellationToken ct = default);

        Task<IEnumerable<T?>> GetListAsync<T>(string key, CancellationToken ct = default);

        Task<long> RemoveListAsync<T>(string redisKey, T value);

        Task SetHashSetAsync<TKey, TValue>(string key, TKey hashField, TValue value, CancellationToken ct = default);

        Task UpdateHashSetAsync<TKeyType, T>(string redisKey, TKeyType hashKey, Action<T> updateAction);

        Task<bool> RemoveHashSetAsync<TKey>(string key, TKey hashField, CancellationToken ct = default);

        Task<TValue?> GetHashSetAsync<TKey, TValue>(string key, TKey hashField, CancellationToken ct = default);
    }
}
