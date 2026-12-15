using ITS440FinalProject.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ITS440FinalProject.Services
{
    public class MockUserService : IUserService
    {
        private readonly List<User> users = new()
        {
            new User
            {
                ID = 1,
                Username = "admin",
                PasswordHash = "1234",
                Email = "admin@example.com",
                Role = "Admin",
                Name = "Administrator"
            },

            new User
            {
                ID = 2,
                Username = "customer",
                PasswordHash = "1234",
                Email = "customer@example.com",
                Role = "Customer",
                Name = "Test Customer"
            }
        };

        private User? currentUser;

        public Task<User?> LoginAsync(string username, string password)
        {
            User? user = users.FirstOrDefault(u =>
                u.Username.Equals(username, StringComparison.OrdinalIgnoreCase) &&
                u.PasswordHash == password);

            currentUser = user;

            return Task.FromResult(currentUser);
        }

        public Task LogoutAsync()
        {
            currentUser = null;

            return Task.CompletedTask;
        }

        public Task<User?> GetCurrentUserAsync()
        {
            return Task.FromResult(currentUser);
        }
    }
}
