using System.Security.Claims;
using ChatApp.Application.DTOs.User;
using ChatApp.Application.InterfacesService;
using ChatApp.WebApi.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChatApp.Tests;

public class UserControllerTests
{
    private static UserController CreateController(Mock<IUserService> service, long tokenUserId)
    {
        var controller = new UserController(service.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    new[] { new Claim(ClaimTypes.NameIdentifier, tokenUserId.ToString()) },
                    "Test"))
            }
        };
        return controller;
    }

    [Fact]
    public async Task UpdateUser_returns_unauthorized_when_route_user_differs_from_token()
    {
        var service = new Mock<IUserService>();
        var controller = CreateController(service, 42);

        var result = await controller.UpdateUser(7, new UserUpdateRequestDTO());

        Assert.IsType<UnauthorizedObjectResult>(result);
        service.Verify(s => s.UpdateUserAsync(It.IsAny<long>(), It.IsAny<UserUpdateRequestDTO>()), Times.Never);
    }

    [Fact]
    public async Task UpdateUser_passes_request_and_returns_ok_when_user_matches()
    {
        var service = new Mock<IUserService>();
        var request = new UserUpdateRequestDTO
        {
            Username = "u",
            FullName = "User",
            Email = "u@example.com"
        };
        service.Setup(s => s.UpdateUserAsync(42, request)).ReturnsAsync(new UserUpdateResponseDTO
        {
            Username = "u",
            FullName = "User",
            Email = "u@example.com",
            AvatarUrl = "/api/v1/files/avatars/a.png"
        });
        var controller = CreateController(service, 42);

        var result = await controller.UpdateUser(42, request);

        var ok = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<UserUpdateResponseDTO>(ok.Value);
        Assert.Equal("u", response.Username);
        service.Verify(s => s.UpdateUserAsync(42, request), Times.Once);
    }

    [Fact]
    public async Task UpdateUserAvatar_returns_unauthorized_when_route_user_differs_from_token()
    {
        var service = new Mock<IUserService>();
        var controller = CreateController(service, 42);

        var result = await controller.UpdateUserAvatar(7, new UserAvatarUpdateRequestDTO());

        Assert.IsType<UnauthorizedObjectResult>(result);
        service.Verify(s => s.UpdateUserAvatarAsync(It.IsAny<long>(), It.IsAny<UserAvatarUpdateRequestDTO>()), Times.Never);
    }

    [Fact]
    public async Task UpdateUserAvatar_passes_request_and_returns_ok_when_user_matches()
    {
        var service = new Mock<IUserService>();
        var request = new UserAvatarUpdateRequestDTO();
        service.Setup(s => s.UpdateUserAvatarAsync(42, request)).ReturnsAsync(new UserUpdateResponseDTO
        {
            Username = "u",
            FullName = "User",
            Email = "u@example.com",
            AvatarUrl = "/api/v1/files/avatars/new.png"
        });
        var controller = CreateController(service, 42);

        var result = await controller.UpdateUserAvatar(42, request);

        var ok = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<UserUpdateResponseDTO>(ok.Value);
        Assert.Equal("/api/v1/files/avatars/new.png", response.AvatarUrl);
        service.Verify(s => s.UpdateUserAvatarAsync(42, request), Times.Once);
    }
}
