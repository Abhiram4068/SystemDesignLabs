using EMS.Repository.Context;
using EMS.Repository.Entities;
using EMS.Repository.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EMS.Api.Seed;

public static class DatabaseSeeder
{
    public static async Task SeedSuperAdminAsync(IApplicationBuilder app)
    {
        // Create a scoped DI scope to resolve AppDbContext
        using var scope = app.ApplicationServices.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        // Apply any pending migrations automatically before seeding
        await context.Database.MigrateAsync();

        // Check if an Admin user already exists — avoid duplicate seeding
        bool adminExists = await context.Users
            .AnyAsync(u => u.Role == UserRoles.Admin && !u.IsDeleted);

        if (adminExists)
            return;

        // IPasswordHasher<T>.HashPassword() requires the user instance + the plain-text password
        var adminUser = new User
        {
            Id                 = Guid.NewGuid(),
            FirstName          = "Super",
            LastName           = "Admin",
            Email              = "admin@ems.com",
            PhoneNumber        = "9000000000",
            EmployeeCode       = 0000,
            DateOfJoining      = DateOnly.FromDateTime(DateTime.UtcNow),
            Role               = UserRoles.Admin,
            ManagerId          = null,
            IsActive           = true,
            MustChangePassword = false,   
            IsDeleted          = false,
            CreatedAt          = DateTime.UtcNow,
            UpdatedAt          = DateTime.UtcNow
        };

        // HashPassword(user, plainTextPassword) — needs the user object as first arg
        adminUser.PasswordHash = passwordHasher.HashPassword(adminUser, "Admin@123");

        context.Users.Add(adminUser);
        await context.SaveChangesAsync();
    }
}
