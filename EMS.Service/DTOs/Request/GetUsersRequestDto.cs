using EMS.Repository.Enums;

namespace EMS.Service.DTOs.Requests;

public class GetUsersRequestDto
{
    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public string? Search { get; set; }

    public UserRoles? Role { get; set; }
}