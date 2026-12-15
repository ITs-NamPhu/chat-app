using ChatApp.Domain.Models;

namespace ChatApp.Domain.InterfacesRepo
{
    public interface IUserRepo
    {
        Task<User?> GetUserByIdAsync(long userId);
        Task UpdateUserAsync(User user);
        Task<bool> ExistsByUsernameAsync(string username, long? excludeUserId = null);
        Task<bool> ExistsByEmailAsync(string email, long? excludeUserId = null);
    }
}
