using ChatApp.Application.DTOs.User;

namespace ChatApp.Application.InterfacesService
{
    public interface IUserService
    {
        Task<UserDTO> GetUserByIdServiceAsync(long userId, long userIdFromToken);
        Task<UserUpdateResponseDTO> UpdateUserAsync(long userId, UserUpdateRequestDTO userDto);
        Task<UserUpdateResponseDTO> UpdateUserAvatarAsync(long userId, UserAvatarUpdateRequestDTO avatarDto);
    }
}
