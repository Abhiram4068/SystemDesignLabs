using EMS.Repository.Enums;

namespace EMS.Service.DTOs.Responses;

public class UserListItemResponseDto
{
    public Guid Id { get; set; }

    public int EmployeeCode { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public UserRoles Role { get; set; }

    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }

    public DateOnly DateOfJoining { get; set; }
    public string? ReportingManagerName { get; set; }
}