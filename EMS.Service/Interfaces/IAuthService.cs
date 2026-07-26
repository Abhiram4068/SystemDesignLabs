using EMS.Service.DTOs.Requests;
using EMS.Service.DTOs.Responses;

namespace EMS.Service.Interfaces;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request);
}