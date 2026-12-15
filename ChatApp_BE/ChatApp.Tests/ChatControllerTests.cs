using System.Security.Claims;
using ChatApp.Application.DTOs.Message;
using ChatApp.Application.InterfacesService;
using ChatApp.WebApi.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChatApp.Tests;

public class ChatControllerTests
{
    [Fact]
    public async Task SendMessage_uses_token_user_id_when_body_omits_sender_id()
    {
        var messageService = new Mock<IMessageService>();
        MessageDTO? passed = null;
        messageService
            .Setup(service => service.SendMessageAsync(It.IsAny<long>(), It.IsAny<MessageDTO>()))
            .Callback<long, MessageDTO>((_, message) => passed = message)
            .ReturnsAsync(new MessageDTO
            {
                Id = 1,
                ConversationId = 7,
                SenderId = 42,
                Content = "hello"
            });

        var controller = new ChatController(messageService.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    new[] { new Claim(ClaimTypes.NameIdentifier, "42") },
                    "Test"))
            }
        };

        var result = await controller.SendMessage(7, new MessageDTO { Content = "hello" });

        Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(passed);
        Assert.Equal(42, passed!.SenderId);
        Assert.Equal("hello", passed.Content);
    }
}
