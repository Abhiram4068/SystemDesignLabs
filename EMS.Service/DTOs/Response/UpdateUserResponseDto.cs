namespace EMS.Service.DTOs.Responses;
public class UpdateUserResponseDto
{
    public Guid Id { get; set; }
    public int EmployeeCode { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
}