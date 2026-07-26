namespace EMS.Service.DTOs.Requests;
//DTO for the request from the client
public class LoginRequestDto
{
    public string Email { get; set;  }=string.Empty;
    public string Password { get; set; } = string.Empty;
}