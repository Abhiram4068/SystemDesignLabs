namespace EMS.Service.Interfaces;

/// <summary>
/// Provides a generic abstraction for caching data.
/// This allows us to switch from In-Memory Cache to Redis
/// without changing the business logic.
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Gets an item from the cache.
    /// Returns null if the key does not exist.
    /// </summary>
    /// <typeparam name="T">Type of object stored in cache.</typeparam>
    /// <param name="key">Unique cache key.</param>
    Task<T?> GetAsync<T>(string key);

    /// <summary>
    /// Stores an item in the cache for a specified duration.
    /// </summary>
    /// <typeparam name="T">Type of object to cache.</typeparam>
    /// <param name="key">Unique cache key.</param>
    /// <param name="value">Object to store.</param>
    /// <param name="expiration">How long the item should remain in cache.</param>
    Task SetAsync<T>(string key, T value, TimeSpan expiration);

    /// <summary>
    /// Removes an item from the cache.
    /// Used when the underlying data changes.
    /// </summary>
    /// <param name="key">Unique cache key.</param>
    Task RemoveAsync(string key);
}