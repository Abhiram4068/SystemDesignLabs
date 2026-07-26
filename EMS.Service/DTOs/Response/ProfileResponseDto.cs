namespace EMS.Service.DTOs.Responses;

public class UserProfileResponseDto
{
    public int EmployeeCode { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Role { get; set; } = string.Empty;
    public DateOnly DateOfJoining { get; set; }
    public string? ManagerName { get; set; }
    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }
}