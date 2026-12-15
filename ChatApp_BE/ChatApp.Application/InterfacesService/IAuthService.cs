using ChatApp.Application.DTOs.Auth;
namespace ChatApp.Application.InterfacesService
{
    public interface IAuthService
    {
        Task<AuthResponseDTO> Login(AuthRequestDTO request);
        Task<AuthResponseDTO> RefreshTokenAsync(RefreshTokenRequestDTO request);
        Task<bool> RegisterAsync(RegisterRequestDTO request);
        Task LogoutAsync(long userId, string refreshToken);
    }
}
