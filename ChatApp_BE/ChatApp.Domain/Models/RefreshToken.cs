namespace ChatApp.Domain.Models
{
    public class RefreshToken
    {
        public long RefreshTokenID { get; set; }

        public long UserID { get; set; }

        public string TokenHash { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public DateTime? RevokedAt { get; set; }
        public bool IsRevoked { get; set; } = false;
        public long? ReplacedByTokenId { get; set; }

        public User? User { get; set; }
    }
}