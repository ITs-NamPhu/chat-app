namespace ChatApp.Application.DTOs.Auth
{
    public class AuthResponseDTO
    {
        public string? Token { get; set; }
        public string? RefreshToken { get; set; }
        public long UserId { get; set; }
        public string? FullName { get; set; }
        public string? AvatarUrl { get; set; }
        public string? SystemRole { get; set; }
    }
}