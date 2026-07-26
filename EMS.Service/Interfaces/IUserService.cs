using EMS.Service.DTOs.Requests;
using EMS.Service.DTOs.Responses;

namespace EMS.Service.Interfaces;

public interface IUserService
{
    //method for admin to create the users
    Task<CreateUserResponseDto> CreateUserAsync(CreateUserRequestDto request);

    //method to get all the users with pagination, search and filter
    Task<PagedUsersResponseDto> GetAllUsersAsync(GetUsersRequestDto request, Guid? managerId = null);

    //method to update the existsing user (used for the enable/disbale user)
    Task<UpdateUserResponseDto> UpdateUserAsync(Guid id, UpdateUserRequestDto request);
    
    //method to enable/disable the user
    Task<UpdateUserStatusResponseDto> UpdateUserStatusAsync(Guid id, UpdateUserStatusRequestDto request);

    //method to view the user details by id
    Task<UserDetailsResponseDto> GetUserDetailsAsync(Guid id, Guid? managerId = null);

    //method to soft delete the user
    Task<SoftDeleteUserResponseDto> SoftDeleteUserAsync(Guid id, SoftDeleteUserRequestDto request);

    //method to change he reporting manager by the admin
    Task<UpdateReportingManagerResponseDto> UpdateReportingManagerAsync(Guid userId, UpdateReportingManagerRequestDto request);

    //method to view the user profile
    Task<UserProfileResponseDto> GetUserProfileAsync(Guid id);

    //method to update the user profile by the authenticated user
    Task<UserProfileResponseDto> UpdateUserProfileAsync(Guid userId, UpdateUserProfileRequestDto request);

    //method to change the users password by the admin
    Task<ResetPasswordResponseDto> ResetPasswordAsync(Guid id);
}