namespace ChatApp.Application.DTOs.User
{
    public class UserUpdateResponseDTO
    {
        public string? Username { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? AvatarUrl { get; set; }
    }
}