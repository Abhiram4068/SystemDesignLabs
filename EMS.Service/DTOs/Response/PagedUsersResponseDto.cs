namespace EMS.Service.DTOs.Responses;

public class PagedUsersResponseDto
{
    public IEnumerable<UserListItemResponseDto> Users { get; set; }
        = Enumerable.Empty<UserListItemResponseDto>();

    public int TotalCount { get; set; }

    public int PageNumber { get; set; }

    public int PageSize { get; set; }

    public int TotalPages { get; set; }
}