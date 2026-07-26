namespace EMS.Service.DTOs.Responses;

public class UpdateUserStatusResponseDto
{
    public Guid Id { get; set; }
    public bool IsActive { get; set; }
    public string Message { get; set; } = string.Empty;
}