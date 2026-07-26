namespace EMS.Service.DTOs.Responses;

public class SoftDeleteUserResponseDto
{
    public Guid Id { get; set; }
    public string Message { get; set; } = string.Empty;
}