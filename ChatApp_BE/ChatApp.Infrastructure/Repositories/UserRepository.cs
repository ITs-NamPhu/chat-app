using ChatApp.Domain.InterfacesRepo;
using ChatApp.Domain.Models;
using ChatApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Infrastructure.Repositories
{
    public class UserRepository : IUserRepo
    {
        private readonly ChatDbContext _context;

        public UserRepository(ChatDbContext context)
        {
            _context = context;
        }

        public async Task<User?> GetUserByIdAsync(long userId)
        {
            return await _context.User.FindAsync(userId);
        }

        public async Task UpdateUserAsync(User user)
        {
            _context.User.Update(user);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> ExistsByUsernameAsync(string username, long? excludeUserId = null)
        {
            return await _context.User.AnyAsync(u =>
                u.Username == username &&
                (!excludeUserId.HasValue || u.UserID != excludeUserId.Value));
        }

        public async Task<bool> ExistsByEmailAsync(string email, long? excludeUserId = null)
        {
            return await _context.User.AnyAsync(u =>
                u.Email == email &&
                (!excludeUserId.HasValue || u.UserID != excludeUserId.Value));
        }
    }
}
