using ITS440FinalProject.DBRepository;
using ITS440FinalProject.Models;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace ITS440FinalProject.Services
{
    public class MySqlUserService : IUserService
    {
        private User? currentUser; //Stores the currently logged in user, and is null if no user is logged in.

        public static string HashPassword(string password)
        {
            string resultingHash2 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
            return resultingHash2;
        }

        public async Task<User?> LoginAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                return null;
            }

            var hash = HashPassword(password);
            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();

            using var SqlStr = new MySqlCommand("SELECT Id, Username, Email, Role, Name FROM Users WHERE Username = @username AND PasswordHash = @passwordHash", conn);
            SqlStr.Parameters.AddWithValue("@username", username);
            SqlStr.Parameters.AddWithValue("@passwordHash", hash);

            using var reader = await SqlStr.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) //if no rows were returned, the login failed and return null
            {
                return null;
            }

            currentUser = new User //Set the currentUser to the user that was returned from the database, and return the currentUser object
            {
                ID = reader.GetInt32("Id"),
                Username = reader.GetString("Username"),
                Email = reader.GetString("Email"),
                Role = reader.GetString("Role"),
                Name = reader.GetString("Name")
            };
            return currentUser;
        }

        public Task<User?> GetCurrentUserAsync()
        {
            return Task.FromResult(currentUser);
        }
        public Task LogoutAsync()
        {
            currentUser = null;
            return Task.CompletedTask;
        }
    }
}
