namespace WebApplication1.DTOs
{
    public class UserUpdateDto
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? Password { get; set; } // optional
        public string Role { get; set; } = "User";
    }
}
