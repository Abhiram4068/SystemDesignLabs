using EMS.Repository.Enums;

namespace EMS.Service.DTOs.Requests;
public class CreateUserRequestDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public DateOnly DateOfJoining { get; set; }
    public UserRoles Role { get; set; }
    public Guid? ReportingManagerId { get; set; }
}