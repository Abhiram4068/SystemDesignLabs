namespace EMS.Service.Configurations;

/// <summary>
/// Stores cache-related configuration values from appsettings.json.
/// </summary>
public class CacheSettings
{
    /// <summary>
    /// Cache duration for a single user.
    /// </summary>
    public int UserCacheDurationMinutes { get; set; }

    /// <summary>
    /// Cache duration for paged user lists.
    /// </summary>
    public int UserListCacheDurationMinutes { get; set; }
}
