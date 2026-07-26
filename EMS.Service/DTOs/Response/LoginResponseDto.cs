namespace EMS.Service.DTOs.Responses;
//DTO for the response that is sent to the client
public class LoginResponseDto
{
    public string AccessToken { get; set; } = string.Empty;

    public string RefreshToken { get; set; } = string.Empty;

    public DateTime AccessTokenExpiry { get; set; }

    public string Role { get; set; } = string.Empty;

    public bool MustChangePassword { get; set; }
}