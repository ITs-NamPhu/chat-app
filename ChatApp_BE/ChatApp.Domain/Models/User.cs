using ChatApp.Domain.Enums;
namespace ChatApp.Domain.Models
{
    public class User
    {
        public long UserID { get; set; }

        public string Username { get; set; }
        public string PasswordHash { get; set; }

        public SystemRole SystemRole { get; set; }

        public string FullName { get; set; }
        public string Email { get; set; }
        public string? AvatarUrl { get; set; }
        public int StatusMessage { get; set; }
        public bool IsOnline { get; set; } = false;

        public int VersionToken { get; set; } = 0;
        public DateTime LastSeenAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<ConversationMember>? ConversationMembers { get; set; } = new List<ConversationMember>();
        public ICollection<Message>? Messages { get; set; } = new List<Message>();

        public ICollection<RefreshToken>? RefreshTokens { get; set; } = new List<RefreshToken>();
    }
}