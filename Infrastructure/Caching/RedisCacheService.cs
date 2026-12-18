using System.Text.Json;
using Application.Abstractions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Infrastructure.Caching;

public sealed class RedisCacheService(IDistributedCache cache, ILogger<RedisCacheService> logger) : ICacheService
{
    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken) where T : class
    {
        try
        {
            var value = await cache.GetStringAsync(key, cancellationToken);
            return value is null ? null : JsonSerializer.Deserialize<T>(value);
        }
        catch (Exception exception)
            when (exception is RedisException or TimeoutException or JsonException)
        {
            logger.LogWarning(exception, "Cache read failed for {CacheKey}", key);
            return null;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken) where T : class
    {
        try
        {
            var options = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = expiration };
            await cache.SetStringAsync(key, JsonSerializer.Serialize(value), options, cancellationToken);
        }
        catch (Exception exception)
            when (exception is RedisException or TimeoutException)
        {
            logger.LogWarning(exception, "Cache write failed for {CacheKey}", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            await cache.RemoveAsync(key, cancellationToken);
        }
        catch (Exception exception)
            when (exception is RedisException or TimeoutException)
        {
            logger.LogWarning(exception, "Cache invalidation failed for {CacheKey}", key);
        }
    }
}