using ChatApp.Application.DTOs.Auth;
using ChatApp.Domain.Models;

namespace ChatApp.Application.InterfacesCommon
{
    // Map thủ công User + token sang AuthResponseDTO.
    public interface IAuthMapper
    {
        AuthResponseDTO ToAuthResponseDTO(User user, string? token, string? refreshToken);
    }
}
