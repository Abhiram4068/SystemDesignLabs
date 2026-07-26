namespace EMS.Service.DTOs.Requests;

public class UpdateUserRequestDto
{
    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public string? Email { get; set; }

    public string? PhoneNumber { get; set; }
}