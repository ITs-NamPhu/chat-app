using ChatApp.Application.DTOs.User;
using ChatApp.Application.InterfacesCommon;
using ChatApp.Application.Share;
using ChatApp.Domain.Models;

namespace ChatApp.Application.Mappings
{
    // Map thủ công User -> DTO, không dùng thư viện hỗ trợ.
    public class UserMapper : IUserMapper
    {
        public UserDTO ToUserDTO(User user)
        {
            return new UserDTO
            {
                UserID = user.UserID,
                Username = user.Username,
                FullName = user.FullName,
                Email = user.Email,
                SystemRole = user.SystemRole.ToString(),
                AvatarUrl = UserAvatarHelper.GetUserAvatarUrl(user.AvatarUrl)
            };
        }

        public UserUpdateResponseDTO ToUserUpdateResponseDTO(User user)
        {
            return new UserUpdateResponseDTO
            {
                Username = user.Username,
                FullName = user.FullName,
                Email = user.Email,
                AvatarUrl = UserAvatarHelper.GetUserAvatarUrl(user.AvatarUrl)
            };
        }
    }
}
