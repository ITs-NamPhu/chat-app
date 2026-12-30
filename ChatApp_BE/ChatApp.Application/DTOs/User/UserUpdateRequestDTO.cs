using System.Text.Json.Serialization;

namespace ChatApp.Application.DTOs.User
{
    public class UserUpdateRequestDTO
    {
        public string? FullName { get; set; }
        public string? Email { get; set; }

        [JsonIgnore]
        public long UserId { get; set; }
    }
}
