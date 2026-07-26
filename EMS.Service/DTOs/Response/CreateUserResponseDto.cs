using EMS.Repository.Enums;

namespace EMS.Service.DTOs.Responses;

public class CreateUserResponseDto
{
    public Guid Id { get; set; }
    public int EmployeeCode { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRoles Role { get; set; }

    public bool IsEmailSent { get; set; }

    public string Message { get; set; } = string.Empty;
}