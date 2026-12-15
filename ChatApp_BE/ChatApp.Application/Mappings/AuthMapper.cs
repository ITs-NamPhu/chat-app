using ChatApp.Application.DTOs.Auth;
using ChatApp.Application.InterfacesCommon;
using ChatApp.Application.Share;
using ChatApp.Domain.Models;

namespace ChatApp.Application.Mappings
{
    // Map thủ công User -> AuthResponseDTO, không dùng thư viện hỗ trợ.
    public class AuthMapper : IAuthMapper
    {
        public AuthResponseDTO ToAuthResponseDTO(User user, string? token, string? refreshToken)
        {
            return new AuthResponseDTO
            {
                Token = token,
                RefreshToken = refreshToken,
                UserId = user.UserID,
                FullName = user.FullName,
                AvatarUrl = UserAvatarHelper.GetUserAvatarUrl(user.AvatarUrl),
                SystemRole = user.SystemRole.ToString()
            };
        }
    }
}
