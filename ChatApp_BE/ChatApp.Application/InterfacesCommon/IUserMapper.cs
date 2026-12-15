using ChatApp.Application.DTOs.User;
using ChatApp.Domain.Models;

namespace ChatApp.Application.InterfacesCommon
{
    // Map thủ công giữa User entity và các DTO của user.
    public interface IUserMapper
    {
        UserDTO ToUserDTO(User user);

        UserUpdateResponseDTO ToUserUpdateResponseDTO(User user);
    }
}
