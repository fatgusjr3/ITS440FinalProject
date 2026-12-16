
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
        private User? currentUser;

        public static string HashPassword(string password)
        {
            string resultingHash2 = Convert.ToHexStringLower(
                SHA256.HashData(Encoding.UTF8.GetBytes(password)));

            return resultingHash2;
        }

        public async Task<User?> LoginAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password))
            {
                return null;
            }

            var hash = HashPassword(password);

            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();

            using var SqlStr = new MySqlCommand(
                "SELECT Id, Username, Email, Role, Name FROM Users " +
                "WHERE Username = @username AND PasswordHash = @passwordHash",
                conn);

            SqlStr.Parameters.AddWithValue("@username", username);
            SqlStr.Parameters.AddWithValue("@passwordHash", hash);

            using var reader = await SqlStr.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                return null;
            }

            currentUser = new User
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

        private static User ReadUser(MySqlDataReader reader)
        {
            int nameOrdinal = reader.GetOrdinal("Name");
            int emailOrdinal = reader.GetOrdinal("Email");

            return new User
            {
                ID = reader.GetInt32("Id"),
                Username = reader.GetString("Username"),
                Email = reader.IsDBNull(emailOrdinal)
                    ? ""
                    : reader.GetString("Email"),
                Role = reader.GetString("Role"),
                Name = reader.IsDBNull(nameOrdinal)
                    ? ""
                    : reader.GetString("Name")
            };
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            var users = new List<User>();

            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();

            using var cmd = new MySqlCommand(
                "SELECT Id, Username, Email, Role, Name FROM Users ORDER BY Username",
                conn);

            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                users.Add(ReadUser(reader));
            }

            return users;
        }

        public async Task<User?> GetUserByIdAsync(int id)
        {
            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();

            using var cmd = new MySqlCommand(
                "SELECT Id, Username, Email, Role, Name FROM Users WHERE Id=@id",
                conn);

            cmd.Parameters.AddWithValue("@id", id);

            using var reader = await cmd.ExecuteReaderAsync();

            return await reader.ReadAsync()
                ? ReadUser(reader)
                : null;
        }

        public async Task CreateUserAsync(User user, string password)
        {
            if (string.IsNullOrWhiteSpace(user.Username) ||
                string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "A username and password are required.");
            }

            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();

            using var cmd = new MySqlCommand(
                "INSERT INTO Users (Username, PasswordHash, Email, Role, Name) " +
                "VALUES (@username, @hash, @email, @role, @name)",
                conn);

            cmd.Parameters.AddWithValue("@username", user.Username);
            cmd.Parameters.AddWithValue("@hash", HashPassword(password));
            cmd.Parameters.AddWithValue("@email", user.Email);
            cmd.Parameters.AddWithValue("@role", user.Role);
            cmd.Parameters.AddWithValue("@name", user.Name);

            try
            {
                await cmd.ExecuteNonQueryAsync();
                user.ID = (int)cmd.LastInsertedId;
            }
            catch (MySqlException ex)
                when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
            {
                throw new InvalidOperationException(
                    "That username is already taken.");
            }
        }

        public async Task<bool> UpdateUserAsync(User user, string? newPassword)
        {
            bool changePassword = !string.IsNullOrWhiteSpace(newPassword);

            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();

            using var cmd = new MySqlCommand(
                "UPDATE Users SET Username=@username, Email=@email, Role=@role, Name=@name" +
                (changePassword ? ", PasswordHash=@hash" : "") +
                " WHERE Id=@id",
                conn);

            cmd.Parameters.AddWithValue("@username", user.Username);
            cmd.Parameters.AddWithValue("@email", user.Email);
            cmd.Parameters.AddWithValue("@role", user.Role);
            cmd.Parameters.AddWithValue("@name", user.Name);
            cmd.Parameters.AddWithValue("@id", user.ID);

            if (changePassword)
            {
                cmd.Parameters.AddWithValue(
                    "@hash",
                    HashPassword(newPassword!));
            }

            int rows;

            try
            {
                rows = await cmd.ExecuteNonQueryAsync();
            }
            catch (MySqlException ex)
                when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
            {
                throw new InvalidOperationException(
                    "That username is already taken.");
            }

            if (rows > 0 &&
                currentUser != null &&
                currentUser.ID == user.ID)
            {
                currentUser.Username = user.Username;
                currentUser.Email = user.Email;
                currentUser.Role = user.Role;
                currentUser.Name = user.Name;
            }

            return rows > 0;
        }

        public async Task<bool> DeleteUserAsync(int id)
        {
            if (currentUser == null ||
                !currentUser.Role.Equals(
                    "Admin",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException(
                    "Only administrators can delete customer accounts.");
            }

            if (currentUser.ID == id)
            {
                return false;
            }

            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();

            using var checkCmd = new MySqlCommand(
                "SELECT COUNT(*) FROM Orders WHERE CustomerID = @id",
                conn);

            checkCmd.Parameters.AddWithValue("@id", id);

            int orderCount = Convert.ToInt32(
                await checkCmd.ExecuteScalarAsync());

            if (orderCount > 0)
            {
                return false;
            }

            using var deleteCmd = new MySqlCommand(
                "DELETE FROM Users WHERE Id = @id AND Role = 'Client'",
                conn);

            deleteCmd.Parameters.AddWithValue("@id", id);

            int rowsAffected = await deleteCmd.ExecuteNonQueryAsync();

            return rowsAffected > 0;
        }
    }
}