using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;

namespace ChatApp.Application.DTOs.User
{
    public class UserAvatarUpdateRequestDTO
    {
        public IFormFile Avatar { get; set; } = null!;

        [JsonIgnore]
        public long UserId { get; set; }
    }
}
