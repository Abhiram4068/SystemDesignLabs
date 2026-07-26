using EMS.Repository.Entities;
using EMS.Repository.Enums;
using EMS.Repository.Interfaces;
using EMS.Service.Configurations;
using EMS.Service.Constants;
using EMS.Service.DTOs.Requests;
using EMS.Service.DTOs.Responses;
using EMS.Service.Exceptions;
using EMS.Service.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EMS.Service.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IPasswordGenerator _passwordGenerator;
    private readonly IEmailService _emailService;
    private readonly ILogger<UserService> _logger;
    // Handles all cache operations.
    private readonly ICacheService _cacheService;
    // Stores cache configuration values.
    private readonly CacheSettings _cacheSettings;

    public UserService(
        IUserRepository userRepository,
        IPasswordHasher<User> passwordHasher,
        IPasswordGenerator passwordGenerator,
        IEmailService emailService,
        ICacheService cacheService,
        IOptions<CacheSettings> cacheSettings,
        ILogger<UserService> logger)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _passwordGenerator = passwordGenerator;
        _emailService = emailService;
        _cacheService = cacheService;

        // Read values from appsettings.json.
        _cacheSettings = cacheSettings.Value;

        _logger = logger;
    }
    //method to create the user
    public async Task<CreateUserResponseDto> CreateUserAsync(CreateUserRequestDto request)
    {
        _logger.LogInformation("Processing create user request for email {Email}.", request.Email);

        //Handling all the business level validations first 
        //
        // Check if email already exists
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var existingUser = await _userRepository.GetByEmailAsync(normalizedEmail);
        if (existingUser != null)
        {
            _logger.LogWarning("Create user failed. Email {Email} is already in use.", normalizedEmail);
            throw new ConflictException("A user with this email already exists");
        }

        // Check phone number uniqueness (if provided)
        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
        {
            var existingPhoneNumber = await _userRepository.GetByPhoneNumberAsync(request.PhoneNumber);
            if (existingPhoneNumber != null)
            {
                _logger.LogWarning("Create user failed. Phone number {PhoneNumber} is already in use.", request.PhoneNumber);
                throw new ConflictException("A user with this phone number already exists");
            }
        }
       
        // Employee must have a reporting manager
        if (request.Role == UserRoles.Employee && !request.ReportingManagerId.HasValue)
        {
            _logger.LogWarning("Create user failed. Reporting manager is required for Employee role.");
            throw new ResourceNotFoundException(
                "Reporting manager is required for employees.");
        }

        // Validate reporting manager: checks for exists? is deleted? is active? is a reporting manager by role?
        User? reportingManager = null;

        if (request.ReportingManagerId.HasValue)
        {
            reportingManager = await _userRepository.GetByIdAsync(request.ReportingManagerId.Value);

            if (reportingManager == null)
            {
                _logger.LogWarning("Create user failed. Reporting manager with Id {ManagerId} not found.", request.ReportingManagerId.Value);
                throw new ResourceNotFoundException("Chosen reporting manager not found.");
            }

            //if (reportingManager.IsDeleted)
            //{
            //    throw new ResourceNotFoundException(
            //        "Reporting manager not found.");
            //}

            //if (!reportingManager.IsActive)
            //{
            //    throw new ResourceNotFoundException(
            //        "Reporting manager is disabled.");
            //}

            if (reportingManager.Role != UserRoles.Manager)
            {
                _logger.LogWarning("Create user failed. Assigned user {ManagerId} is not a Manager.", request.ReportingManagerId.Value);
                throw new ResourceNotFoundException(
                    "Cannot assign employee as manager.");
            }
        }
       
        // Generate temporary password to be send via mail and is stored as hashed in db
        string temporaryPassword = _passwordGenerator.GenerateTemporaryPassword();

        // Generate employee code by taking the max emp code from db
        var maxEmpCode = await _userRepository.GetMaxEmployeeHighestCodeAsync();
        var employeeCode = maxEmpCode+1;

        // Create User entity
        var user = new User
        {
            EmployeeCode = employeeCode,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = normalizedEmail,
            PhoneNumber = request.PhoneNumber,
            DateOfJoining = request.DateOfJoining,
            Role = request.Role,
            ManagerId = request.ReportingManagerId,

            IsActive = true,
            MustChangePassword = true,
            IsDeleted = false,
            DeletedAt = null,

            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Hash password and adding to the user entity
        user.PasswordHash = _passwordHasher.HashPassword(user, temporaryPassword);

        // Save user
        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();

        _logger.LogInformation("User created successfully in database. UserId: {UserId}, EmployeeCode: {EmployeeCode}", user.Id, user.EmployeeCode);

        // Send credentials email
        try
        {
            var FullName = $"{user.FirstName} {user.LastName}";
            await _emailService.SendUserCredentialsAsync(FullName, user.Email, temporaryPassword);
            _logger.LogInformation("Credentials email sent successfully to {Email} for UserId: {UserId}", user.Email, user.Id);
        }
        catch(Exception ex)
        {
            _logger.LogError(ex, "Failed to send credentials email to {Email} for UserId: {UserId}", user.Email, user.Id);

            return new CreateUserResponseDto
            {
                Id = user.Id,
                EmployeeCode = user.EmployeeCode,
                FullName = $"{user.FirstName} {user.LastName}",
                Email = user.Email,
                Role = user.Role,
                IsEmailSent = false,
                Message = "User created successfully, but the credentials email could not be sent."
            };
        }

        // Return CreateUserResponse after success mail sent
        return new CreateUserResponseDto
        {
            Id = user.Id,
            EmployeeCode = user.EmployeeCode,
            FullName = $"{user.FirstName} {user.LastName}",
            Email = user.Email,
            Role = user.Role,
            IsEmailSent = true,
            Message = "User created successfully. Credentials have been sent to the user's email."
        };

    }

    //service layer implementaion for user list
    public async Task<PagedUsersResponseDto> GetAllUsersAsync(GetUsersRequestDto request, Guid? managerId = null)
    {
        _logger.LogInformation("Retrieving paged users list. PageNumber: {PageNumber}, PageSize: {PageSize}, Search: {Search}, Role: {Role}, ManagerId: {ManagerId}",
            request.PageNumber, request.PageSize, request.Search, request.Role, managerId);

        // Generate a unique cache key for this request.
        string cacheKey = CacheKeys.Users(
            request.PageNumber,
            request.PageSize,
            request.Search,
            request.Role,
            managerId);

        // Try to retrieve the paged response from cache.
        var cachedResponse = await _cacheService.GetAsync<PagedUsersResponseDto>(cacheKey);

        // If found, return the cached response.
        if (cachedResponse != null)
        {
            return cachedResponse;
        }

        var (users, totalCount) = await _userRepository.GetAllUsersAsync(
            request.PageNumber,
            request.PageSize,
            request.Search,
            request.Role,
            managerId);

        var userDtos = users.Select(u => new UserListItemResponseDto
        {
            Id = u.Id,
            EmployeeCode = u.EmployeeCode,
            FirstName = u.FirstName,
            LastName = u.LastName,
            Email = u.Email,
            Role = u.Role,
            IsActive = u.IsActive,
            IsDeleted = u.IsDeleted,
            DateOfJoining = u.DateOfJoining,
            ReportingManagerName = u.Manager == null
            ? null
            : $"{u.Manager.FirstName} {u.Manager.LastName}"
         });

        var response = new PagedUsersResponseDto
        {
            Users = userDtos,
            TotalCount = totalCount,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalPages = (int)Math.Ceiling((double)totalCount / request.PageSize)
        };

        await _cacheService.SetAsync(
            cacheKey,
            response,
            TimeSpan.FromMinutes(_cacheSettings.UserListCacheDurationMinutes));

        return response;
    }

    //service layer implementation for updating user 
    public async Task<UpdateUserResponseDto> UpdateUserAsync(Guid id, UpdateUserRequestDto request)
    {
        _logger.LogInformation("Updating user with UserId: {UserId}", id);

        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            _logger.LogWarning("Update user failed. User with UserId {UserId} not found.", id);
            throw new ResourceNotFoundException("User not found");
        }
        if(user.IsDeleted)
        {
            _logger.LogWarning("Update user failed. User with UserId {UserId} is deleted.", id);
            throw new ResourceNotFoundException("Cannot update a deleted user");
        }

        //only check if the email needs to be changed to it would check whether the request contains email
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            if (string.Equals(user.Email, request.Email, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Update user failed for UserId {UserId}. New email is same as current email.", id);
                throw new BadRequestException("New email cannot be the same as the current email.");
            }
           
            var existingUser = await _userRepository.GetByEmailAsync(normalizedEmail);
            if (existingUser != null && existingUser.Id != id)
            {
                _logger.LogWarning("Update user failed for UserId {UserId}. Email {Email} is already in use.", id, normalizedEmail);
                throw new ConflictException($"The email '{normalizedEmail}' is already in use.");
            }
        }

        //only check if the phone no needs to be changed to it would check whether the request contains phone no
        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
        {
            if (string.Equals(user.PhoneNumber, request.PhoneNumber, StringComparison.Ordinal))
            {
                _logger.LogWarning("Update user failed for UserId {UserId}. New phone number is same as current phone number.", id);
                throw new BadRequestException("New phone number cannot be the same as the current phone number.");
            }

            var existingUser = await _userRepository.GetByPhoneNumberAsync(request.PhoneNumber);
            if (existingUser != null && existingUser.Id != id)
            {
                _logger.LogWarning("Update user failed for UserId {UserId}. Phone number {PhoneNumber} is already in use.", id, request.PhoneNumber);
                throw new ConflictException($"The phone number '{request.PhoneNumber}' is already in use.");
            }
        }

        //flag to check whether any value have been updated
        bool isUpdated = false;

        //modify the existing value no need to use new since that would make a new db row
        if (!string.IsNullOrWhiteSpace(request.FirstName))
        {
            
            user.FirstName = request.FirstName;
            isUpdated = true;
        }
        if (!string.IsNullOrWhiteSpace(request.LastName))
        {
            
            user.LastName = request.LastName;
            isUpdated = true;
        }
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            user.Email = request.Email.Trim().ToLowerInvariant();
            isUpdated = true;
        }
        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
        {
            user.PhoneNumber = request.PhoneNumber;
            isUpdated = true;
        }

        if (isUpdated)
        {
            //set the updated at as now
            user.UpdatedAt = DateTime.UtcNow;
            //save the changes
            await _userRepository.SaveChangesAsync();
            _logger.LogInformation("Successfully updated user details for UserId: {UserId}", id);
            await _cacheService.RemoveAsync(CacheKeys.User(user.Id));
            _logger.LogInformation($"Successfully invalidated the cache key for user:{user.Id}");
        }
        else
        {
            _logger.LogInformation("No user detail changes detected for UserId: {UserId}", id);
        }

        //return the response as dto
        return new UpdateUserResponseDto
        {
            Id = user.Id,
            EmployeeCode = user.EmployeeCode,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber
        };
    }

    //service layer implementation to enable/disable the user
    public async Task<UpdateUserStatusResponseDto> UpdateUserStatusAsync(Guid id, UpdateUserStatusRequestDto request)
    {
        _logger.LogInformation("Updating user status for UserId: {UserId}. Target IsActive state: {IsActive}", id, request.IsActive);

        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            _logger.LogWarning("Update user status failed. User with UserId {UserId} not found.", id);
            throw new ResourceNotFoundException("User not found");
        }
        if (user.Role == UserRoles.Admin)
        {
            _logger.LogWarning("Update user status failed. User {UserId} is Admin.", id);
            throw new BadRequestException("Administrator accounts cannot be enabled or disabled.");
        }
        if (user.IsDeleted )
        {
            _logger.LogWarning("Update user status failed. User {UserId} is deleted.", id);
            throw new ResourceNotFoundException("Cannot perform the requested action on a deleted user.");
        }

        // Avoid unnecessary updates
        if (user.IsActive == request.IsActive!.Value)
        {
            _logger.LogWarning("Update user status failed. User {UserId} already has IsActive: {IsActive}.", id, user.IsActive);
            throw new BadRequestException(
                request.IsActive.Value
                    ? "User is already enabled."
                    : "User is already disabled.");
        }

        //update the status if all the validation passes
        user.IsActive = request.IsActive!.Value;
        user.UpdatedAt = DateTime.UtcNow;
        await _userRepository.SaveChangesAsync();

        _logger.LogInformation("Successfully updated user status for UserId: {UserId}. IsActive is now {IsActive}.", user.Id, user.IsActive);

        await _cacheService.RemoveAsync(CacheKeys.User(user.Id));
        _logger.LogInformation($"Successfully invalidated the cache key for user:{user.Id}");

        //return the repsponse 
        return new UpdateUserStatusResponseDto
        {
            Id = user.Id,
            IsActive = user.IsActive,
            Message = user.IsActive
            ? "User enabled successfully."
            : "User disabled successfully."
        };
    }

    //service layer implementation for viewing the user detials
    public async Task<UserDetailsResponseDto> GetUserDetailsAsync(Guid id, Guid? managerId = null)
    {
        _logger.LogInformation("Fetching user details for UserId: {UserId}, ManagerIdFilter: {ManagerId}", id, managerId);

        // Unique cache key for this user.
        string cacheKey = CacheKeys.User(id);

        // Try to get the user details from cache.
        var user = await _cacheService.GetAsync<User>(cacheKey);

        //if user not found in cache
        if (user == null)
        {
            _logger.LogInformation("User not found in cache. Fetching from database.");
            user = await _userRepository.GetByIdAsync(id);
            if (user == null)
            {
                _logger.LogWarning("Get user details failed. User with UserId {UserId} not found.", id);
                throw new ResourceNotFoundException("User not found");
            }

            // Store the response in cache for 5 minutes.
            await _cacheService.SetAsync(
                cacheKey,
                user,
                TimeSpan.FromMinutes(_cacheSettings.UserCacheDurationMinutes));

        }              

        // If requester is a Manager, verify that the target user reports to this manager and is not soft deleted
        if (managerId.HasValue && (user.ManagerId != managerId.Value || user.IsDeleted))
        {
            _logger.LogWarning("Get user details failed. User {UserId} does not report to Manager {ManagerId} or is deleted.", id, managerId.Value);
            throw new ResourceNotFoundException("User not found");
        }

        var response = new UserDetailsResponseDto
        {
            Id = user.Id,
            EmployeeCode = user.EmployeeCode,

            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = $"{user.FirstName} {user.LastName}",

            Email = user.Email,
            PhoneNumber = user.PhoneNumber,

            Role = user.Role,
            DateOfJoining = user.DateOfJoining,

            ManagerId = user.ManagerId,
            ManagerName = user.Manager == null
            ? null
            : $"{user.Manager.FirstName} {user.Manager.LastName}",

            IsActive = user.IsActive,
            IsDeleted = user.IsDeleted,
            MustChangePassword = user.MustChangePassword,

            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            DeletedAt = user.DeletedAt,
            LastLoginAt = user.LastLoginAt
        };

        return response;
    }


    //service layer implementation for soft deleting the user
    public async Task<SoftDeleteUserResponseDto> SoftDeleteUserAsync(Guid id, SoftDeleteUserRequestDto request)
    {
        _logger.LogInformation("Updating soft delete status for UserId: {UserId}. Target IsDeleted: {IsDeleted}", id, request.Delete);

        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            _logger.LogWarning("Soft delete user failed. User with UserId {UserId} not found.", id);
            throw new ResourceNotFoundException("User not found.");
        }

        if (user.Role == UserRoles.Admin)
        {
            _logger.LogWarning("Soft delete user failed. User {UserId} is Admin.", id);
            throw new BadRequestException("Administrator accounts cannot be enabled or disabled.");
        }

        // Avoid unnecessary updates
        if (user.IsDeleted == request.Delete!.Value)
        {
            _logger.LogWarning("Soft delete user failed. User {UserId} already has IsDeleted: {IsDeleted}.", id, user.IsDeleted);
            throw new BadRequestException(
                request.Delete.Value
                    ? "User is already deleted."
                    : "User is already restored.");
        }

        //update the status if all the validation passes
        user.IsDeleted = request.Delete.Value;
        user.DeletedAt = request.Delete.Value
        ? DateTime.UtcNow
        : null;
        user.UpdatedAt = DateTime.UtcNow;
        await _userRepository.SaveChangesAsync();

        _logger.LogInformation("Successfully updated soft delete status for UserId: {UserId}. IsDeleted is now {IsDeleted}.", user.Id, user.IsDeleted);

        await _cacheService.RemoveAsync(CacheKeys.User(user.Id));
        _logger.LogInformation($"Successfully invalidated the cache key for user:{user.Id}");

        //return the repsponse
        return new SoftDeleteUserResponseDto
        {
            Id = user.Id,
            Message = user.IsDeleted
           ? "User deleted successfully."
           : "User restored successfully."
        };
    }

    //service layer implementation for admin change reporting manger
    public async Task<UpdateReportingManagerResponseDto> UpdateReportingManagerAsync(Guid id, UpdateReportingManagerRequestDto request)
    {
        _logger.LogInformation("Updating reporting manager for UserId: {UserId} to ManagerId: {ManagerId}", id, request.ReportingManagerId);

        var user = await _userRepository.GetByIdAsync(id);
        var manager = await _userRepository.GetByIdAsync(request.ReportingManagerId);

        //validation for employee
        if (user == null)
        {
            _logger.LogWarning("Update reporting manager failed. Employee with UserId {UserId} not found.", id);
            throw new ResourceNotFoundException("Employee not found");
        }

        if (user.IsDeleted)
        {
            _logger.LogWarning("Update reporting manager failed. Employee with UserId {UserId} is deleted.", id);
            throw new BadRequestException("Employee not found");
        }

        if (user.Role == UserRoles.Admin)
        {
            _logger.LogWarning("Update reporting manager failed. Employee {UserId} is Admin.", id);
            throw new BadRequestException("Chosen Employee is an admin");
        }
         
        if (user.Id == request.ReportingManagerId)
        {
            _logger.LogWarning("Update reporting manager failed. Employee {UserId} attempted to self-assign as manager.", id);
            throw new BadRequestException("An employee cannot be assigned as their own reporting manager.");
        }

        //validation for reporting manager
        if (manager == null)
        {
            _logger.LogWarning("Update reporting manager failed. Reporting manager with Id {ManagerId} not found.", request.ReportingManagerId);
            throw new ResourceNotFoundException("Reporting manager not found.");
        }
        if (manager.IsDeleted)
        {
            _logger.LogWarning("Update reporting manager failed. Reporting manager {ManagerId} is deleted.", request.ReportingManagerId);
            throw new BadRequestException("Cannot assign a deleted user as reporting manager.");
        }
        if (!manager.IsActive)
        {
            _logger.LogWarning("Update reporting manager failed. Reporting manager {ManagerId} is inactive.", request.ReportingManagerId);
            throw new BadRequestException("Cannot assign an inactive manager as reporting manager.");
        }
        if (manager.Role != UserRoles.Manager)
        {
            _logger.LogWarning("Update reporting manager failed. Target user {ManagerId} is not a Manager.", request.ReportingManagerId);
            throw new BadRequestException("Selected user is not a manager.");
        }
        if (user.ManagerId == manager.Id)
        {
            _logger.LogWarning("Update reporting manager failed. UserId {UserId} is already assigned to ManagerId {ManagerId}.", id, manager.Id);
            throw new BadRequestException("Employee is already assigned to this reporting manager.");
        }

        //update the reporting manager
        user.ManagerId = manager.Id;
        await _userRepository.SaveChangesAsync();

        _logger.LogInformation("Successfully updated reporting manager for UserId: {UserId} to ManagerId: {ManagerId}", user.Id, manager.Id);

        await _cacheService.RemoveAsync(CacheKeys.User(user.Id));
        _logger.LogInformation($"Successfully invalidated the cache key for user:{user.Id}");

        //send the response
        return new UpdateReportingManagerResponseDto
        {
            UserId = user.Id,
            ReportingManagerId = manager.Id,
            Message = "Reporting manager updated successfully."
        };

    }

    // Service layer implementation to view the profile for the logged-in user
    public async Task<UserProfileResponseDto> GetUserProfileAsync(Guid id)
    {
        _logger.LogInformation("Retrieving profile for user ID: {UserId}", id);

        var user = await _userRepository.GetByIdAsync(id);

        if (user == null || user.IsDeleted)
        {
            _logger.LogWarning("Profile retrieval failed. User not found or deleted. User ID: {UserId}", id);
            throw new ResourceNotFoundException("User not found");
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("Profile retrieval failed. User account is disabled. User ID: {UserId}", id);
            throw new BadRequestException("User account is disabled.");
        }

        _logger.LogInformation("Profile retrieved successfully for user ID: {UserId}", id);

        return new UserProfileResponseDto
        {
            EmployeeCode = user.EmployeeCode,
            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = $"{user.FirstName} {user.LastName}",
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role.ToString(),
            DateOfJoining = user.DateOfJoining,
            ManagerName = user.Manager != null
                ? $"{user.Manager.FirstName} {user.Manager.LastName}"
                : null,
            IsActive = user.IsActive,
            MustChangePassword = user.MustChangePassword
        };
    }

    // Service layer implementation to update profile for the logged-in user
    public async Task<UserProfileResponseDto> UpdateUserProfileAsync(Guid userId, UpdateUserProfileRequestDto request)
    {
        _logger.LogInformation("Processing update profile request for UserId: {UserId}", userId);

        var user = await _userRepository.GetByIdAsync(userId);

        if (user == null || user.IsDeleted)
        {
            _logger.LogWarning("Profile update failed. User not found or deleted. UserId: {UserId}", userId);
            throw new ResourceNotFoundException("User not found");
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("Profile update failed. User account is disabled. UserId: {UserId}", userId);
            throw new BadRequestException("User account is disabled.");
        }

        // Validate that at least one updatable field is supplied in PATCH request
        if (request.FirstName == null && request.LastName == null && request.PhoneNumber == null)
        {
            _logger.LogWarning("Profile update failed for UserId {UserId}. No fields provided to update.", userId);
            throw new BadRequestException("At least one field (FirstName, LastName, or PhoneNumber) must be provided for update.");
        }

        // Validate FirstName if provided
        if (request.FirstName != null)
        {
            if (string.IsNullOrWhiteSpace(request.FirstName))
            {
                _logger.LogWarning("Profile update failed for UserId {UserId}. First name is empty or whitespace.", userId);
                throw new BadRequestException("First name cannot be empty or whitespace.");
            }
            user.FirstName = request.FirstName.Trim();
        }

        // Validate LastName if provided
        if (request.LastName != null)
        {
            if (string.IsNullOrWhiteSpace(request.LastName))
            {
                _logger.LogWarning("Profile update failed for UserId {UserId}. Last name is empty or whitespace.", userId);
                throw new BadRequestException("Last name cannot be empty or whitespace.");
            }
            user.LastName = request.LastName.Trim();
        }

        // Validate PhoneNumber if provided
        if (request.PhoneNumber != null)
        {
            var trimmedPhone = request.PhoneNumber.Trim();

            if (!string.IsNullOrEmpty(trimmedPhone))
            {
                // If phone number is changing, check uniqueness across active users
                if (!string.Equals(user.PhoneNumber, trimmedPhone, StringComparison.OrdinalIgnoreCase))
                {
                    var existingUserWithPhone = await _userRepository.GetByPhoneNumberAsync(trimmedPhone);
                    if (existingUserWithPhone != null && existingUserWithPhone.Id != userId)
                    {
                        _logger.LogWarning("Profile update failed for UserId {UserId}. Phone number {PhoneNumber} is already in use by another user.", userId, trimmedPhone);
                        throw new ConflictException("The phone number is already in use by another user.");
                    }
                }
                user.PhoneNumber = trimmedPhone;
            }
            else
            {
                // If empty string passed for PhoneNumber, set it to null
                user.PhoneNumber = null;
            }
        }

        user.UpdatedAt = DateTime.UtcNow;

        await _userRepository.SaveChangesAsync();

        _logger.LogInformation("Profile updated successfully for UserId: {UserId}", userId);

        await _cacheService.RemoveAsync(CacheKeys.User(user.Id));
        _logger.LogInformation($"Successfully invalidated the cache key for user:{user.Id}");

        return new UserProfileResponseDto
        {
            EmployeeCode = user.EmployeeCode,
            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = $"{user.FirstName} {user.LastName}",
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role.ToString(),
            DateOfJoining = user.DateOfJoining,
            ManagerName = user.Manager != null
                ? $"{user.Manager.FirstName} {user.Manager.LastName}"
                : null,
            IsActive = user.IsActive,
            MustChangePassword = user.MustChangePassword
        };
    }


    //service layer implementatiom for admin change the users password and mail them
    public async Task<ResetPasswordResponseDto> ResetPasswordAsync(Guid id)
    {
        _logger.LogInformation("Processing password reset request for UserId: {UserId}", id);

        var user = await _userRepository.GetByIdAsync(id);

        if (user == null)
        {
            _logger.LogWarning("Reset password failed. User with UserId {UserId} not found.", id);
            throw new ResourceNotFoundException("User not found.");
        }

        if (user.IsDeleted)
        {
            _logger.LogWarning("Reset password failed. User with UserId {UserId} is deleted.", id);
            throw new BadRequestException("Cannot change the password for a deleted user.");
        }

        if (user.Role == UserRoles.Admin)
        {
            _logger.LogWarning("Reset password failed. User {UserId} is an Admin account.", id);
            throw new BadRequestException("Administrator passwords cannot be reset through this endpoint.");
        }

        string temporaryPassword = _passwordGenerator.GenerateTemporaryPassword();
        user.PasswordHash = _passwordHasher.HashPassword(user, temporaryPassword);

        user.MustChangePassword = true;
        user.UpdatedAt = DateTime.UtcNow;

        await _userRepository.SaveChangesAsync();

        _logger.LogInformation("Password hash updated in database for UserId: {UserId}", id);

        try
        {
            await _emailService.SendPasswordResetEmailAsync(
                user.FirstName,
                user.Email,
                temporaryPassword
            );
            _logger.LogInformation("Password reset email sent successfully to {Email} for UserId: {UserId}", user.Email, user.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send password reset email to {Email} for UserId: {UserId}", user.Email, user.Id);
        }

        _logger.LogInformation("Successfully completed password reset for UserId: {UserId}", id);

        return new ResetPasswordResponseDto
        {
            message = "Password reset successfully. A temporary password has been sent to the user's email."
        };
    }

}