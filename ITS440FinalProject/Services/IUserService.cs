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
    }
}
