using EMS.Repository.Enums;

namespace EMS.Service.DTOs.Responses;

public class UserDetailsResponseDto
{
    // User Information
    public Guid Id { get; set; }
    public int EmployeeCode { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }

    // Employee Information
    public UserRoles Role { get; set; }
    public DateOnly DateOfJoining { get; set; }

    // Reporting Manager
    public Guid? ManagerId { get; set; }
    public string? ManagerName { get; set; }

    // Account Status
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
    public bool MustChangePassword { get; set; }

    // Audit Information
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}