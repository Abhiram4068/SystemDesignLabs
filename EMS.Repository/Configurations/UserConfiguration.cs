using EMS.Repository.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EMS.Repository.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        // Table
        builder.ToTable("Users");

        // Primary Key
        builder.HasKey(u => u.Id);

        // Personal Information
        builder.Property(u => u.FirstName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.LastName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(u => u.PhoneNumber)
            .HasMaxLength(20);

        // Employee Information
        builder.Property(u => u.EmployeeCode)
            .IsRequired();

        builder.Property(u => u.DateOfJoining)
            .IsRequired();

        // Authentication
        builder.Property(u => u.PasswordHash)
            .IsRequired()
            .HasMaxLength(500);

        // Authorization
        builder.Property(u => u.Role)
            .IsRequired();

        // Account Status
        builder.Property(u => u.IsActive)
            .HasDefaultValue(true);

        builder.Property(u => u.MustChangePassword)
            .HasDefaultValue(true);

        builder.Property(u => u.IsDeleted)
            .HasDefaultValue(false);

        builder.Property(u => u.DeletedAt);

        // Audit Information
        builder.Property(u => u.CreatedAt)
            .IsRequired();

        builder.Property(u => u.UpdatedAt)
            .IsRequired();

        // Reporting Hierarchy
        builder.HasOne(u => u.Manager)
            .WithMany(u => u.Employees)
            .HasForeignKey(u => u.ManagerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(u => u.Email)
            .IsUnique();

        builder.HasIndex(u => u.EmployeeCode)
            .IsUnique();

        builder.HasIndex(u => u.ManagerId);

        builder.HasIndex(u => u.IsDeleted);
    }
}