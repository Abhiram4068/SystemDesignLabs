using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using EMS.Service.Interfaces;

namespace EMS.Service.Services;

/// <summary>
/// Handles caching using ASP.NET Core's built-in IMemoryCache.
/// This implementation can later be replaced with Redis without
/// changing the business logic.
/// </summary>
public class MemoryCacheService : ICacheService
{
    // Provides access to the in-memory cache.
    private readonly IMemoryCache _memoryCache;

    // Used to write cache-related logs.
    private readonly ILogger<MemoryCacheService> _logger;

    /// <summary>
    /// Constructor for dependency injection.
    /// </summary>
    public MemoryCacheService(IMemoryCache memoryCache,ILogger<MemoryCacheService> logger)
    {
        _memoryCache = memoryCache;
        _logger = logger;
    }

    /// <summary>
    /// Gets an item from the cache.
    /// Returns null if the key does not exist.
    /// </summary>
    public Task<T?> GetAsync<T>(string key)
    {
        // Try to retrieve the value from the cache.
        if (_memoryCache.TryGetValue(key, out T? value))
        {
            // Cache Hit
            _logger.LogInformation("Cache HIT for key: {CacheKey}", key);

            return Task.FromResult(value);
        }

        // Cache Miss
        _logger.LogInformation("Cache MISS for key: {CacheKey}", key);

        return Task.FromResult(default(T));
    }

    /// <summary>
    /// Stores an item in the cache.
    /// </summary>
    public Task SetAsync<T>(string key, T value, TimeSpan expiration)
    {
        // Configure how long the item should stay in cache.
        var cacheOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration
        };

        // Store the item in memory.
        _memoryCache.Set(key, value, cacheOptions);

        // Log cache creation.
        _logger.LogInformation(
            "Cache SET for key: {CacheKey}. Expires in {Minutes} minutes.",
            key,
            expiration.TotalMinutes);

        return Task.CompletedTask;
    }

    /// <summary>
    /// Removes an item from the cache.
    /// </summary>
    public Task RemoveAsync(string key)
    {
        // Remove the item from memory.
        _memoryCache.Remove(key);

        // Log cache removal.
        _logger.LogInformation("Cache REMOVED for key: {CacheKey}", key);

        return Task.CompletedTask;
    }
}