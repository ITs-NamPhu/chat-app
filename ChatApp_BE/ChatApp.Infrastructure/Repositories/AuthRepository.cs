using ChatApp.Domain.InterfacesRepo;
using ChatApp.Domain.Models;
using Microsoft.EntityFrameworkCore;
using ChatApp.Infrastructure.Persistence;
namespace ChatApp.Infrastructure.Repositories
{
    public class AuthRepository : IAuthRepo
    {
        private readonly ChatDbContext _context;

        public AuthRepository(ChatDbContext context)
        {
            _context = context;
        }

        public async Task<User> GetUserAuth(string username)
        {
            return await _context.User.FirstOrDefaultAsync(u => u.Username == username);
        }

        public async Task<User?> GetUserById(long userId)
        {
            return await _context.User.FirstOrDefaultAsync(u => u.UserID == userId);
        }

        public async Task<bool> ExistsByUsername(string username)
        {
            return await _context.User.AnyAsync(u => u.Username == username);
        }

        public async Task<bool> ExistsByEmail(string email)
        {
            return await _context.User.AnyAsync(u => u.Email == email);
        }

        public async Task AddUser(User user)
        {
            await _context.User.AddAsync(user);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateUser(User user)
        {
            _context.User.Update(user);
            await _context.SaveChangesAsync();
        }

        public async Task<RefreshToken?> GetRefreshTokenByHashAsync(string tokenHash)
        {
            return await _context.RefreshToken
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash);
        }

        public async Task CreateRefreshTokenAsync(RefreshToken token)
        {
            await _context.RefreshToken.AddAsync(token);
            await _context.SaveChangesAsync();
        }

        public async Task<RefreshToken?> RotateRefreshTokenAsync(
            long oldTokenId, string newTokenHash, DateTime newExpiresAt, DateTime now)
        {
            var old = await _context.RefreshToken
                .AsNoTracking()
                .Where(t => t.RefreshTokenID == oldTokenId)
                .Select(t => new { t.UserID })
                .FirstOrDefaultAsync();

            if (old == null)
            {
                return null;
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var newToken = new RefreshToken
            {
                UserID = old.UserID,
                TokenHash = newTokenHash,
                ExpiresAt = newExpiresAt
            };

            await _context.RefreshToken.AddAsync(newToken);
            await _context.SaveChangesAsync();

            var affected = await _context.RefreshToken
                .Where(t => t.RefreshTokenID == oldTokenId
                    && t.RevokedAt == null
                    && !t.IsRevoked
                    && t.ExpiresAt > now)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.IsRevoked, true)
                    .SetProperty(t => t.ReplacedByTokenId, newToken.RefreshTokenID));

            if (affected != 1)
            {
                await transaction.RollbackAsync();
                _context.Entry(newToken).State = EntityState.Detached;
                return null;
            }

            await transaction.CommitAsync();
            return newToken;
        }

        public async Task RevokeAllActiveRefreshTokensAsync(long userId, DateTime now)
        {
            await _context.RefreshToken
                .Where(t => t.UserID == userId && t.RevokedAt == null && !t.IsRevoked)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.IsRevoked, true));
        }

        public async Task<bool> RevokeRefreshTokenOnLogoutAsync(
            long userId, string tokenHash, DateTime now)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var affected = await _context.RefreshToken
                .Where(t => t.UserID == userId
                    && t.TokenHash == tokenHash
                    && t.RevokedAt == null
                    && !t.IsRevoked)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.IsRevoked, true));

            if (affected != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }

            await _context.User
                .Where(u => u.UserID == userId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(u => u.VersionToken, u => u.VersionToken + 1));

            await transaction.CommitAsync();
            return true;
        }
    }
}
