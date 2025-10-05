namespace WebApplication1.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Role { get; set; } = "User";

        public int ActiveStatus { get; set; } = 1;

        public DateTime? CreatedDate { get; set; }  // nullable
        public DateTime? ModifiedDate { get; set; } // nullable


    }
}
