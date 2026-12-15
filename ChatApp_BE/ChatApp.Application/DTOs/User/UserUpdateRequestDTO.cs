using System.Text.Json.Serialization;

namespace ChatApp.Application.DTOs.User
{
    public class UserUpdateRequestDTO
    {
        public string? Username { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public IFormFile? AvatarUrl { get; set; }

        [JsonIgnore]
        public long UserId { get; set; }
    }
}
