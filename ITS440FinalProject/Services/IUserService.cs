
using ITS440FinalProject.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ITS440FinalProject.Services
{
    public interface IUserService
    {
        Task<User?> LoginAsync(string username, string password);
        Task LogoutAsync();
        Task<User?> GetCurrentUserAsync();

        Task<List<User>> GetAllUsersAsync();
        Task<User?> GetUserByIdAsync(int id);
        Task CreateUserAsync(User user, string password);
        Task<bool> UpdateUserAsync(User user, string? newPassword);
        Task<bool> DeleteUserAsync(int id);
    }
}
