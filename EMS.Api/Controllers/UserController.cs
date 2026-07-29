using EMS.Service.DTOs.Requests;
using EMS.Service.DTOs.Responses;
using EMS.Service.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace EMS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ILogger<UserController> _logger;

    public UserController(IUserService userService, ILogger<UserController> logger)
    {
        _userService = userService;
        _logger = logger;
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(CreateUserResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CreateUserResponseDto>> CreateUser([FromBody] CreateUserRequestDto request)
    {
        _logger.LogInformation("HTTP POST api/user - Request received to create user with email {Email}.", request.Email);

        var response = await _userService.CreateUserAsync(request);

        _logger.LogInformation("HTTP POST api/user - Successfully created user with email {Email}.", request.Email);

        return StatusCode(StatusCodes.Status201Created, response);
    }

    [EnableRateLimiting("ReadPolicy")]
    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(PagedUsersResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedUsersResponseDto>> GetAllUsers(
    [FromQuery] GetUsersRequestDto request)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value;
        Guid? managerId = null;

        if (role == "Manager")
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                            ?? User.FindFirst("sub")?.Value;
            if (Guid.TryParse(userIdStr, out var parsedManagerId))
            {
                managerId = parsedManagerId;
            }
        }

        _logger.LogInformation("HTTP GET api/user - Request received to fetch users. RequesterRole: {Role}, ManagerIdFilter: {ManagerId}", role, managerId);

        var response = await _userService.GetAllUsersAsync(request, managerId);

        _logger.LogInformation("HTTP GET api/user - Successfully fetched users. TotalCount: {TotalCount}", response.TotalCount);

        return Ok(response);
    }


    [HttpPatch("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(UpdateUserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserRequestDto request)
    {
        _logger.LogInformation("HTTP PATCH api/user/{Id} - Request received to update user.", id);

        var result = await _userService.UpdateUserAsync(id, request);

        _logger.LogInformation("HTTP PATCH api/user/{Id} - Successfully updated user.", id);

        return Ok(result);
    }

    [HttpPost("{id:guid}/status")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(UpdateUserStatusResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UpdateUserStatusResponseDto>> UpdateUserStatus(Guid id, [FromBody] UpdateUserStatusRequestDto request)
    {
        _logger.LogInformation("HTTP POST api/user/{UserId}/status - Request received to update user status to IsActive: {IsActive}", id, request.IsActive);

        var response = await _userService.UpdateUserStatusAsync(id, request);

        _logger.LogInformation("HTTP POST api/user/{UserId}/status - Successfully updated user status.", id);

        return Ok(response);
    }

    [EnableRateLimiting("ReadPolicy")]
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin, Manager")]
    [ProducesResponseType(typeof(UserDetailsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<UserDetailsResponseDto>> GetUserById(Guid id)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value;
        Guid? managerId = null;

        if (role == "Manager")
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                            ?? User.FindFirst("sub")?.Value;
            if (Guid.TryParse(userIdStr, out var parsedManagerId))
            {
                managerId = parsedManagerId;
            }
        }

        _logger.LogInformation("HTTP GET api/user/{UserId} - Request received to fetch user details. RequesterRole: {Role}, ManagerIdFilter: {ManagerId}", id, role, managerId);

        var response = await _userService.GetUserDetailsAsync(id, managerId);

        _logger.LogInformation("HTTP GET api/user/{UserId} - Successfully fetched user details.", id);

        return Ok(response);
    }

    [HttpPost("{id:guid}/delete")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(SoftDeleteUserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SoftDeleteUserResponseDto>> SoftDeleteUser(
    Guid id,
    [FromBody] SoftDeleteUserRequestDto request)
    {
        _logger.LogInformation("HTTP POST api/user/{UserId}/delete - Request received to soft delete user.", id);

        var response = await _userService.SoftDeleteUserAsync(id, request);

        _logger.LogInformation("HTTP POST api/user/{UserId}/delete - Successfully soft deleted user.", id);

        return Ok(response);
    }


    [HttpPatch("{id:guid}/reporting-manager")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(UpdateReportingManagerResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UpdateReportingManagerResponseDto>> UpdateReportingManager(
        Guid id,
        [FromBody] UpdateReportingManagerRequestDto request)
    {
        _logger.LogInformation("HTTP PATCH api/user/{UserId}/reporting-manager - Request received to update reporting manager.", id);

        var response = await _userService.UpdateReportingManagerAsync(id, request);

        _logger.LogInformation("HTTP PATCH api/user/{UserId}/reporting-manager - Successfully updated reporting manager.", id);

        return Ok(response);
    }

    [EnableRateLimiting("ReadPolicy")]
    [HttpGet("profile")]
    [ProducesResponseType(typeof(UserProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserProfileResponseDto>> GetProfile()
    {
        var subClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub) 
                       ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(subClaim) || !Guid.TryParse(subClaim, out var userId))
        {
            return Unauthorized();
        }

        _logger.LogInformation("HTTP GET api/profile - Request received to fetch profile for UserId: {UserId}", userId);

        var response = await _userService.GetUserProfileAsync(userId);

        _logger.LogInformation("HTTP GET api/profile - Successfully fetched profile for UserId: {UserId}", userId);

        return Ok(response);
    }

    [HttpPatch("profile")]
    [ProducesResponseType(typeof(UserProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserProfileResponseDto>> UpdateProfile([FromBody] UpdateUserProfileRequestDto request)
    {
        var subClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub) 
                       ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(subClaim) || !Guid.TryParse(subClaim, out var userId))
        {
            return Unauthorized();
        }

        _logger.LogInformation("HTTP PATCH api/user/profile - Request received to update profile for UserId: {UserId}", userId);

        var response = await _userService.UpdateUserProfileAsync(userId, request);

        _logger.LogInformation("HTTP PATCH api/user/profile - Successfully updated profile for UserId: {UserId}", userId);

        return Ok(response);
    }


    [HttpPatch("{id:guid}/reset-password")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ResetPasswordResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ResetPassword(Guid id)
    {
        _logger.LogInformation("Received password reset request for UserId: {UserId}", id);

        var response = await _userService.ResetPasswordAsync(id);

        _logger.LogInformation("Password reset completed successfully for UserId: {UserId}", id);

        return Ok(response);
    }
}