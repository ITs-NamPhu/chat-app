using ChatApp.Domain.Models;

namespace ChatApp.Domain.InterfacesRepo
{
    public interface IAuthRepo
    {
        Task<User> GetUserAuth(string username);
        Task<User?> GetUserById(long userId);
        Task<bool> ExistsByUsername(string username);
        Task<bool> ExistsByEmail(string email);
        Task AddUser(User user);
        Task UpdateUser(User user);
        Task<RefreshToken?> GetRefreshTokenByHashAsync(string tokenHash);
        Task CreateRefreshTokenAsync(RefreshToken token);
        Task<RefreshToken?> RotateRefreshTokenAsync(long oldTokenId, string newTokenHash, DateTime newExpiresAt, DateTime now);
        Task RevokeAllActiveRefreshTokensAsync(long userId, DateTime now);
        Task<bool> RevokeRefreshTokenOnLogoutAsync(long userId, string tokenHash, DateTime now);
    }
}
