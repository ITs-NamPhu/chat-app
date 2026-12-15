using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using ChatApp.Application.InterfacesService;
using ChatApp.Application.DTOs.Auth;

namespace ChatApp.WebApi.Controllers
{
    [Route("api/v1/[controller]")]
    [ApiController]
    public class AuthController : CustomControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] AuthRequestDTO request)
        {
            var result = await _authService.Login(request);

            return Success(result, "Login successful");
        }

        [HttpPost("refresh-token")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDTO request)
        {
            var result = await _authService.RefreshTokenAsync(request);

            return Success(result, "Refresh token successful");
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDTO request)
        {
            var result = await _authService.RegisterAsync(request);
            if (!result)
                return Failure<object>(1, "Registration failed", 400);

            return Success<object>(null, "Registration successful");
        }

        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestDTO request)
        {
            var userIDToken = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!long.TryParse(userIDToken, out var userId))
                return Failure<object>(401, "Thông tin ID người dùng không hợp lệ.", 401);

            await _authService.LogoutAsync(userId, request.RefreshToken ?? string.Empty);

            return Success<object>(null, "Logout successful");
        }
    }
}
