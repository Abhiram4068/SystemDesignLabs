using EMS.Repository.Enums;

namespace EMS.Repository.Entities
{
    public class User
    {
        // Primary Key
        public Guid Id { get; set; }

        // Personal Information
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }

        // Employee Information
        public int EmployeeCode { get; set; }
        public DateOnly DateOfJoining { get; set; }

        // Authentication
        public string PasswordHash { get; set; } = string.Empty;

        // Authorization
        public UserRoles Role { get; set; }

        // Reporting Hierarchy
        public Guid? ManagerId { get; set; }
        public User? Manager { get; set; }
        public ICollection<User> Employees { get; set; } = new List<User>();

        // Account Status
        public bool IsActive { get; set; } = true;
        public bool MustChangePassword { get; set; } = true;

        // Soft Delete
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // Audit Information
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }
    }
}