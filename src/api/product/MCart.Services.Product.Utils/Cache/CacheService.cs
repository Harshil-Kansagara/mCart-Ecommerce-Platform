using System.Text.Json;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using StackExchange.Redis;

namespace MCart.Services.Product.Utils.Cache
{
    public class CacheService : ICacheService
    {
        private readonly IDatabase _db;
        private readonly string _prefix;
        private readonly ILogger<CacheService> _logger;
        private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        public CacheService(IConnectionMultiplexer redis,
                            IOptions<RedisOptions> options,
                            ILogger<CacheService> logger)
        {
            _db = redis.GetDatabase(options.Value.DbIndex);
            _prefix = options.Value.Prefix;
            _logger = logger;
        }

        private string GetFullKey(string key) => $"{_prefix}{key}";

        public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
        {
            
            try
            {
                var value = await _db.StringGetAsync(GetFullKey(key));
                if (value.IsNullOrEmpty)
                {
                    return default;
                }

                return JsonSerializer.Deserialize<T>(value.ToString(), _jsonOptions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting key {Key} from Redis", key);
                return default;
            }
        }

        /// <summary>
        /// Strings the set.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="redisKey">The redis key.</param>
        /// <param name="value">The value.</param>
        /// <param name="expiry">The expiry.</param>
        /// <returns></returns>
        public async Task<bool> SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken ct = default)
        {
            try
            {
                var serialized = JsonSerializer.Serialize(value, _jsonOptions);
                return await _db.StringSetAsync(GetFullKey(key), serialized, expiry);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting key {Key} in Redis", key);
                return false;
            }
        }

        public async Task<bool> RemoveAsync(string key, CancellationToken ct = default)
        {
            try
            {
                return await _db.KeyDeleteAsync(GetFullKey(key));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing key {Key} from Redis", key);
                return false;
            }
        }

        public async Task SetListAsync<T>(string key, T value, CancellationToken ct = default)
        {
            await _db.ListRightPushAsync(GetFullKey(key), JsonSerializer.Serialize(value, _jsonOptions));
        }

        public async Task<IEnumerable<T?>> GetListAsync<T>(string key, CancellationToken ct = default)
        {
            var data = await _db.ListRangeAsync(GetFullKey(key));
            return data.Select(x => JsonSerializer.Deserialize<T>(x.ToString(), _jsonOptions));
        }

        public async Task<long> RemoveListAsync<T>(string redisKey, T value)
        {
            var serializedValue = JsonSerializer.Serialize(value);
            return await _db.ListRemoveAsync(GetFullKey(redisKey), serializedValue);
        }

        public async Task SetHashSetAsync<TKey, TValue>(string key, TKey hashField, TValue value, CancellationToken ct = default)
        {
            try
            {
                var serialized = JsonSerializer.Serialize(value, _jsonOptions);
                await _db.HashSetAsync(GetFullKey(key), hashField!.ToString(), serialized);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting hashset {Key} for field {Field}", key, hashField);
            }
        }

        public async Task UpdateHashSetAsync<TKeyType, T>(string redisKey, TKeyType hashKey, Action<T> updateAction)
        {
            var serializeObject = await _db.HashGetAsync(GetFullKey(redisKey), hashKey!.ToString());

            if (!serializeObject.IsNullOrEmpty)
            {
                var data = JsonSerializer.Deserialize<T>((string)serializeObject!);
                updateAction(data!);
                var updatedSerializedObject = JsonSerializer.Serialize(data);
                _db.HashSet(_prefix + redisKey, [new HashEntry(hashKey!.ToString(), updatedSerializedObject)]);
            }
        }

        public async Task<TValue?> GetHashSetAsync<TKey, TValue>(string key, TKey hashField, CancellationToken ct = default)
        {
            try
            {
                var value = await _db.HashGetAsync(GetFullKey(key), hashField!.ToString());
                return value.HasValue ? JsonSerializer.Deserialize<TValue>(value.ToString(), _jsonOptions) : default;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting hashset {Key} for field {Field}", key, hashField);
                return default;
            }
        }

        public async Task<bool> RemoveHashSetAsync<TKey>(string key, TKey hashField, CancellationToken ct = default)
        {
            try
            {
                return await _db.HashDeleteAsync(GetFullKey(key), hashField!.ToString());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting hashset field {Field} from {Key}", hashField, key);
                return false;
            }
        }
    }
}
