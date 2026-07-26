namespace EMS.Service.DTOs.Responses;

public class UpdateReportingManagerResponseDto
{
    public Guid UserId { get; set; }

    public Guid ReportingManagerId { get; set; }

    public string Message { get; set; } = string.Empty;
}