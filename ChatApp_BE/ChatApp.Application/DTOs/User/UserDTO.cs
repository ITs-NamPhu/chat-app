namespace ChatApp.Application.DTOs.User
{
    public class UserDTO
    {
        public long UserID { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string SystemRole { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
    }
}
