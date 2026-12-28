using System.Security.Claims;
using ChatApp.Application.Common;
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

    [Fact]
    public async Task PostMedia_uses_token_user_route_conversation_and_request()
    {
        var messageService = new Mock<IMessageService>();
        ConfirmAndSendMediaMessageRequest? passed = null;
        messageService
            .Setup(service => service.ConfirmUpload(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<ConfirmAndSendMediaMessageRequest>()))
            .Callback<long, long, ConfirmAndSendMediaMessageRequest>((_, _, request) => passed = request)
            .ReturnsAsync(new MessageDTO
            {
                Id = 5,
                ConversationId = 7,
                SenderId = 42,
                MediaUrl = "https://s3/view",
                OriginalFileName = "a.jpg"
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
        var request = new ConfirmAndSendMediaMessageRequest
        {
            ObjectKey = "temp/chat/7/42/a.jpg",
            OriginalFileName = "a.jpg",
            ContentType = "image/jpeg",
            FileSize = 1024,
            MediaType = "Image",
            Caption = "cap"
        };

        var result = await controller.PostMedia(7, request);

        var ok = Assert.IsType<OkObjectResult>(result);
        messageService.Verify(service => service.ConfirmUpload(42, 7, request), Times.Once);
        Assert.Same(request, passed);
        var response = Assert.IsType<ApiResponse<MessageDTO>>(ok.Value);
        Assert.Equal(5, response.Dt!.Id);
        Assert.Equal("https://s3/view", response.Dt.MediaUrl);
    }

    [Fact]
    public async Task GetPresignURL_uses_token_user_and_route_conversation()
    {
        var messageService = new Mock<IMessageService>();
        messageService
            .Setup(service => service.GetPresignUpload(
                It.IsAny<long>(),
                It.IsAny<long>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<long>()))
            .ReturnsAsync(new PresignedUploadResponse { UploadUrl = "u", ObjectKey = "k" });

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

        var result = await controller.GetPresignURL(7, new RequestFileUpload
        {
            UserId = 999,
            RoomId = 1,
            FileName = "a.jpg",
            ContentType = "image/jpeg",
            FileSize = 1024
        });

        var ok = Assert.IsType<OkObjectResult>(result);
        messageService.Verify(
            service => service.GetPresignUpload(42, 7, "a.jpg", "image/jpeg", 1024),
            Times.Once);
        var response = Assert.IsType<ApiResponse<PresignedUploadResponse>>(ok.Value);
        Assert.Equal("u", response.Dt!.UploadUrl);
    }

    [Fact]
    public async Task RefreshMediaUrls_uses_token_user_route_conversation_and_message_ids()
    {
        var messageService = new Mock<IMessageService>();
        long passedUserId = 0;
        long passedConversationId = 0;
        IEnumerable<long>? passedIds = null;
        messageService
            .Setup(service => service.RefreshMediaUrlsAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<IEnumerable<long>?>()))
            .Callback<long, long, IEnumerable<long>?>((userId, conversationId, ids) =>
            {
                passedUserId = userId;
                passedConversationId = conversationId;
                passedIds = ids;
            })
            .ReturnsAsync(new List<RefreshedMediaUrlDTO>
            {
                new()
                {
                    MessageId = 5,
                    MediaUrl = "https://s3/new",
                    ExpiresAt = new DateTime(2026, 12, 26, 10, 0, 0, DateTimeKind.Utc)
                }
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

        var result = await controller.RefreshMediaUrls(7, new RefreshMediaUrlsRequest
        {
            MessageIds = new List<long> { 5, 6 }
        });

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(42, passedUserId);
        Assert.Equal(7, passedConversationId);
        Assert.Equal(new long[] { 5, 6 }, passedIds);
        var response = Assert.IsType<ApiResponse<List<RefreshedMediaUrlDTO>>>(ok.Value);
        Assert.Equal("https://s3/new", response.Dt![0].MediaUrl);
    }

    [Fact]
    public async Task RefreshMediaUrls_accepts_null_body()
    {
        var messageService = new Mock<IMessageService>();
        IEnumerable<long>? passedIds = new[] { 0L };
        messageService
            .Setup(service => service.RefreshMediaUrlsAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<IEnumerable<long>?>()))
            .Callback<long, long, IEnumerable<long>?>((_, _, ids) => passedIds = ids)
            .ReturnsAsync(new List<RefreshedMediaUrlDTO>());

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

        var result = await controller.RefreshMediaUrls(7, null);

        Assert.IsType<OkObjectResult>(result);
        Assert.Null(passedIds);
    }
}
