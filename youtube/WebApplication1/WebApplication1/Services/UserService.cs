using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using WebApplication1.DTOs;
using WebApplication1.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WebApplication1.Services
{
    public class UserService
    {
        private readonly IConfiguration _config;
        private readonly string _connectionString;

        public UserService(IConfiguration config)
        {
            _config = config;
            _connectionString = _config.GetConnectionString("DefaultConnection")
                                ?? throw new InvalidOperationException("Connection string not found.");
        }

        // Register new user
        public bool Register(UserRegisterDto dto)
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand("sp_Post_InsertUser", conn);
            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("@Username", dto.Username);
            cmd.Parameters.AddWithValue("@PasswordHash", BCrypt.Net.BCrypt.HashPassword(dto.Password));
            cmd.Parameters.AddWithValue("@Role", dto.Role);


            var resultParam = new SqlParameter("@Result", SqlDbType.Int) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(resultParam);

            cmd.ExecuteNonQuery();

            return (int)resultParam.Value == 1;
        }


        // Update user
        public bool UpdateUser(UserUpdateDto dto)
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            using var cmd = new SqlCommand("sp_UpdateUser", conn);
            cmd.CommandType = System.Data.CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("@UserId", dto.UserId);
            cmd.Parameters.AddWithValue("@Username", dto.Username);

            if (!string.IsNullOrEmpty(dto.Password))
                cmd.Parameters.AddWithValue("@Password", BCrypt.Net.BCrypt.HashPassword(dto.Password));
            else
                cmd.Parameters.AddWithValue("@Password", DBNull.Value);

            cmd.Parameters.AddWithValue("@Role", dto.Role);

            var returnParameter = cmd.Parameters.Add("@ReturnVal", System.Data.SqlDbType.Int);
            returnParameter.Direction = System.Data.ParameterDirection.ReturnValue;

            cmd.ExecuteNonQuery();

            return (int)returnParameter.Value == 1;
        }


        // Login user
        public string? Login(UserLoginDto dto)
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand("sp_LoginUser", conn);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Username", dto.Username);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                var user = new User
                {
                    Id = Convert.ToInt32(reader["UserId"]),
                    Username = reader["Username"].ToString() ?? "",
                    PasswordHash = reader["PasswordHash"].ToString() ?? "",
                    Role = reader["Role"].ToString() ?? "User"
                };

                if (BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                    return GenerateJwtToken(user);
            }
            return null;
        }

        public List<UserReadDto> GetAllUsers()
        {
            var users = new List<UserReadDto>();

            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            using var cmd = new SqlCommand("sp_GetAllUsers", conn);
            cmd.CommandType = CommandType.StoredProcedure;

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                users.Add(new UserReadDto
                {
                    Id = Convert.ToInt32(reader["UserId"]),
                    Username = reader["Username"].ToString() ?? "",
                    Role = reader["Role"].ToString() ?? "User"
                });
            }

            return users;
        }




        // Delete (Soft Delete)
        public bool DeleteUser(int userId, string currentUserRole)
        {
            // Only Admins can delete
            if (currentUserRole != "Admin")
                return false;

            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            using var cmd = new SqlCommand("sp_DeleteUser", conn);
            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("@UserId", userId);

            var resultParam = new SqlParameter("@Result", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(resultParam);

            cmd.ExecuteNonQuery();

            return (int)resultParam.Value == 1;
        }

        // Generate JWT
        private string GenerateJwtToken(User user)
        {
            var key = _config["Jwt:Key"]!;
            var claims = new[]
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role)
            };
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(double.Parse(_config["Jwt:DurationInMinutes"]!)),
                signingCredentials: credentials
            );
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
