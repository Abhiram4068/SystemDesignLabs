using EMS.Repository.Entities;
using EMS.Repository.Interfaces;
using EMS.Repository.Context;
using Microsoft.EntityFrameworkCore;
using EMS.Repository.Enums;
using Microsoft.Extensions.Logging;

namespace EMS.Repository.Implementations;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;
    private readonly ILogger<UserRepository> _logger;

    public UserRepository(AppDbContext context, ILogger<UserRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    //returns the user with that email
    public async Task<User?> GetByEmailAsync(string email)
    {
        _logger.LogInformation("Fetching user by email: {Email}", email);
        var user = await _context.Users.FirstOrDefaultAsync(x => x.Email == email);
        if (user is null)
        {
            _logger.LogWarning("User with email {Email} was not found.", email);
        }
        return user;
    }

    //returns the user with that id
    public async Task<User?> GetByIdAsync(Guid id)
    {
        _logger.LogInformation("Fetching user by Id: {UserId}", id);
        var user = await _context.Users.Include(u => u.Manager).FirstOrDefaultAsync(x => x.Id == id);
        if (user is null)
        {
            _logger.LogWarning("User with Id {UserId} was not found.", id);
        }
        return user;
    }

    //returns all the user with pagination, search and filter
    public async Task<(IEnumerable<User> Users, int TotalCount)> GetAllUsersAsync(int pageNumber, int pageSize, string? search, UserRoles? role, Guid? managerId = null)
    {
        _logger.LogInformation("Fetching users list with parameters - PageNumber: {PageNumber}, PageSize: {PageSize}, Search: {Search}, Role: {Role}, ManagerId: {ManagerId}", pageNumber, pageSize, search, role, managerId);

        IQueryable<User> query = _context.Users.Where(u => u.Role != UserRoles.Admin).Include(u => u.Manager);

        // Filter by manager id if provided (for Manager role views, excluding soft-deleted users)
        if (managerId.HasValue)
        {
            query = query.Where(u => u.ManagerId == managerId.Value && !u.IsDeleted);
        }
        //search by first name, last name or email
        if (!string.IsNullOrWhiteSpace(search))
        {
            string searchTerm = search.Trim().ToLower();
            query = query.Where(u =>
                u.FirstName.ToLower().Contains(searchTerm) ||
                u.LastName.ToLower().Contains(searchTerm) ||
                u.Email.ToLower().Contains(searchTerm)
            );
        }
        //filter by role
        if (role.HasValue)
        {
            //filters the query with the matching role value
            query = query.Where(u => u.Role == role.Value);
        }
        int totalCount = await query.CountAsync();

        List<User> users = await query
            .OrderBy(u => u.FirstName)
            .Skip((pageNumber - 1) * pageSize) // Skip records from previous pages
            .Take(pageSize)                    // Retrieve only the current page records
            .ToListAsync();

        _logger.LogInformation("Fetched {Count} users out of total {TotalCount}.", users.Count, totalCount);
        return (users, totalCount);
    }

    //returns the user with that phone number
    public async Task<User?> GetByPhoneNumberAsync(string phoneNumber)
    {
        _logger.LogInformation("Fetching user by phone number: {PhoneNumber}", phoneNumber);
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.PhoneNumber == phoneNumber);
        if (user is null)
        {
            _logger.LogWarning("User with phone number {PhoneNumber} was not found.", phoneNumber);
        }
        return user;
    }

    // Returns the highest employee code (0 if no users exist)
    public async Task<int> GetMaxEmployeeHighestCodeAsync()
    {
        _logger.LogInformation("Fetching highest employee code.");
        var hasAny = await _context.Users.AnyAsync();

        if (!hasAny)
        {
            _logger.LogInformation("No users found in database. Returning max employee code as 0.");
            return 0;
        }

        var maxCode = await _context.Users.MaxAsync(u => u.EmployeeCode);
        _logger.LogInformation("Highest employee code found: {MaxCode}", maxCode);

        return maxCode;
    }

    //insert the user to save to db
    //repository should not automatically commit changes.
    public async Task AddAsync(User user)
    {
        _logger.LogInformation(
        "Adding new user entity to database context.");
        await _context.Users.AddAsync(user);
    }

    //save the changes to the db
    public async Task SaveChangesAsync()
    {
        _logger.LogInformation("Saving changes to database context.");
        await _context.SaveChangesAsync();
        _logger.LogInformation("Database changes saved successfully.");
    }
}