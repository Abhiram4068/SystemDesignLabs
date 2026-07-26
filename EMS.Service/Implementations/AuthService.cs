using EMS.Repository.Entities;
using EMS.Repository.Interfaces;
using EMS.Service.Configurations;
using EMS.Service.DTOs.Requests;
using EMS.Service.DTOs.Responses;
using EMS.Service.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using EMS.Service.Exceptions;

namespace EMS.Service.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IJwtService _jwtService;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IJwtService jwtService,
        IPasswordHasher<User> passwordHasher,
        IOptions<JwtSettings> jwtOptions,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _jwtService = jwtService;
        _passwordHasher = passwordHasher;
        _jwtSettings = jwtOptions.Value;
        _logger = logger;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request)
    {
        _logger.LogInformation(
            "Processing login request for email {Email}.",
            request.Email);

        var user = await _userRepository.GetByEmailAsync(request.Email);

        if (user is null)
        {
            _logger.LogWarning(
                "Login failed. User with email {Email} was not found.",
                request.Email);

            throw new AuthenticationException("Invalid email or password.");
        }

        if (user.IsDeleted)
        {
            _logger.LogWarning(
                "Login failed. Deleted account attempted to login. UserId: {UserId}",
                user.Id);

            throw new AuthenticationException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            _logger.LogWarning(
                "Login failed. Disabled account attempted to login. UserId: {UserId}",
                user.Id);

            throw new AuthenticationException("Invalid email or password.");
        }

        var passwordVerificationResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);

        if (passwordVerificationResult == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning(
                "Login failed. Invalid password for UserId: {UserId}",
                user.Id);

            throw new AuthenticationException("Invalid email or password.");
        }

        _logger.LogInformation(
            "Updating last login timestamp for UserId: {UserId}",
            user.Id);

        user.LastLoginAt = DateTime.UtcNow;
        await _userRepository.SaveChangesAsync();

        var expiryTime = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpiryMinutes);

        _logger.LogInformation(
            "Generating JWT tokens for UserId: {UserId}",
            user.Id);

        var accessToken = _jwtService.GenerateAccessToken(user, expiryTime);
        var refreshToken = _jwtService.GenerateRefreshToken(user);

        _logger.LogInformation(
            "User {UserId} logged in successfully.",
            user.Id);

        return new LoginResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            AccessTokenExpiry = expiryTime,
            Role = user.Role.ToString(),
            MustChangePassword = user.MustChangePassword
        };
    }
}