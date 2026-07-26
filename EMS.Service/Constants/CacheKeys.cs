using EMS.Repository.Enums;

namespace EMS.Service.Constants;

/// Generates cache keys used throughout the application.
public static class CacheKeys
{
    /// Cache key for a single user.
    public static string User(Guid id)
    {
        return $"user:{id}";
    }
    /// Cache key for the paginated user list.
    public static string Users(
        int pageNumber,
        int pageSize,
        string? search,
        UserRoles? role,
        Guid? managerId)
    {
        return $"users:" +
               $"page:{pageNumber}:" +
               $"size:{pageSize}:" +
               $"search:{search ?? "none"}:" +
               $"role:{role?.ToString() ?? "all"}:" +
               $"manager:{managerId?.ToString() ?? "none"}";
    }
}