using EMS.Repository.Entities;
using EMS.Repository.Enums;

namespace EMS.Repository.Interfaces;

public interface IUserRepository
{
    //to check the user exists and also used for avoiding adding duplicate user
    Task<User?> GetByEmailAsync(string email);
    //to get the user by id 
    Task<User?> GetByIdAsync(Guid id);
    //to get all the users with pagination, search and filter
    Task<(IEnumerable<User> Users, int TotalCount)> GetAllUsersAsync(int pageNumber, int pageSize, string? search, UserRoles? role, Guid? managerId = null);
    //to check the user with the phone number
    Task<User?> GetByPhoneNumberAsync(string phoneNumber);
    //get the max employee sequence number from the db (0 if no users exist)
    Task<int> GetMaxEmployeeHighestCodeAsync();
    //add users to be saved to the db
    Task AddAsync(User user);
    //to save the changes to the db
    Task SaveChangesAsync();
}