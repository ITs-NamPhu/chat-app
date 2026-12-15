using System.Security.Claims;
using ChatApp.Application.DTOs.Auth;
using ChatApp.Application.InterfacesService;
using ChatApp.WebApi.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChatApp.Tests;

public class AuthControllerRefreshTokenTests
{
    private readonly Mock<IAuthService> _service = new();

    [Fact]
    public async Task RefreshToken_returns_success_envelope_with_tokens()
    {
        var response = new AuthResponseDTO
        {
            Token = "new-jwt",
            RefreshToken = "new-refresh",
            UserId = 7
        };
        _service.Setup(s => s.RefreshTokenAsync(It.Is<RefreshTokenRequestDTO>(r =>
                r.RefreshToken == "old-refresh")))
            .ReturnsAsync(response);

        var result = await new AuthController(_service.Object)
            .RefreshToken(new RefreshTokenRequestDTO { RefreshToken = "old-refresh" });

        var ok = Assert.IsType<OkObjectResult>(result);
        var envelope = Assert.IsType<ChatApp.Application.Common.ApiResponse<AuthResponseDTO>>(ok.Value);
        Assert.Equal(0, envelope.Ec);
        Assert.Same(response, envelope.Dt);
    }

    [Fact]
    public async Task Logout_passes_body_refresh_token_and_user_id_to_service()
    {
        _service.Setup(s => s.LogoutAsync(7, "raw-refresh")).Returns(Task.CompletedTask);
        var controller = new AuthController(_service.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, "7")
                    }, "test"))
                }
            }
        };

        var result = await controller.Logout(new RefreshTokenRequestDTO
        {
            RefreshToken = "raw-refresh"
        });

        Assert.IsType<OkObjectResult>(result);
        _service.Verify(s => s.LogoutAsync(7, "raw-refresh"), Times.Once);
    }
}
