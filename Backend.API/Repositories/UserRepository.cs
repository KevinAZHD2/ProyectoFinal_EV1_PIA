using Microsoft.Extensions.Configuration;
using MySql.Data.MySqlClient;
using Shared.Models;
using System.Data;
using System.Threading.Tasks;

namespace Backend.API.Repositories
{
    public interface IUserRepository
    {
        Task<User> GetUserByUsernameAsync(string username);
        Task CreateUserAsync(User user);
    }

    public class UserRepository : IUserRepository
    {
        private readonly string connectionString;

        public UserRepository(IConfiguration configuration)
        {
            this.connectionString = configuration.GetConnectionString("MySqlConnection");
        }

        private MySqlConnection GetConnection()
        {
            return new MySqlConnection(this.connectionString);
        }

        public async Task<User> GetUserByUsernameAsync(string username)
        {
            User user = null;
            using (var conn = GetConnection())
            {
                await conn.OpenAsync();
                var query = "SELECT * FROM Users WHERE Username = @user LIMIT 1";
                var cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@user", username);

                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        user = new User
                        {
                            Id = reader.GetInt32("Id"),
                            Username = reader.GetString("Username"),
                            Password = reader.GetString("Password"),
                            Role = reader.GetString("Role")
                        };
                    }
                }
            }
            return user;
        }
        public async Task CreateUserAsync(User user)
        {
            using (var conn = GetConnection())
            {
                await conn.OpenAsync();
                // Insertamos el nuevo usuario
                var query = "INSERT INTO Users (Username, Password, Role) VALUES (@User, @Pass, @Role)";
                var cmd = new MySqlCommand(query, conn);

                cmd.Parameters.AddWithValue("@User", user.Username);
                cmd.Parameters.AddWithValue("@Pass", user.Password);
                // Si no viene rol, le ponemos 'User' por defecto
                cmd.Parameters.AddWithValue("@Role", string.IsNullOrEmpty(user.Role) ? "User" : user.Role);

                await cmd.ExecuteNonQueryAsync();
            }
        }
    }
}