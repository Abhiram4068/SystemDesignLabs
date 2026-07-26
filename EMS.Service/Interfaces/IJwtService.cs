using EMS.Repository.Entities;

namespace EMS.Service.Interfaces;

public interface IJwtService
{
    string GenerateAccessToken(User user, DateTime expiry);

    string GenerateRefreshToken(User user);
}