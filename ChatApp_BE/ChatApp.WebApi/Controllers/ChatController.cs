using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

using ChatApp.Application.DTOs.Message;
using ChatApp.Application.InterfacesService;
using ChatApp.Application.Share;

namespace ChatApp.WebApi.Controllers
{

    [Route("api/[controller]")]
    [Authorize(Roles = AppRoles.AdminOrMember)]
    [ApiController]
    public class ChatController : CustomControllerBase
    {
        private readonly IMessageService _messageService;

        public ChatController(IMessageService messageService)
        {
            _messageService = messageService;
        }

        [HttpPost("{conversationId}/messages")]
        public async Task<IActionResult> SendMessage([FromRoute] long conversationId, [FromBody] MessageDTO command)
        {
            long userId = GetUserIdFromToken();
            command.SenderId = userId;

            var result = await _messageService.SendMessageAsync(conversationId, command);
            return Ok(result);
        }

        [HttpGet("{conversationId:long}/messages")]
        public async Task<IActionResult> GetMessages(
            [FromRoute] long conversationId,
            [FromQuery] int limit = 20,
            [FromQuery] DateTime? cursorCreatedAt = null,
            [FromQuery] long? cursorMessageId = null,
            [FromQuery] string direction = "older")
        {
            long userId = GetUserIdFromToken();
            var result = await _messageService.GetMessagesAsync(
                conversationId,
                userId,
                limit,
                cursorCreatedAt,
                cursorMessageId,
                direction);

            return Success(result.Items, meta: new
            {
                result.NextCursorCreatedAt,
                result.NextCursorMessageId,
                result.HasMore,
                result.NextCursorCreatedAtNewer,
                result.NextCursorMessageIdNewer,
                result.HasMoreNewer
            });
        }

        [HttpGet("{conversationId:long}/messages/search")]
        public async Task<IActionResult> SearchMessages(
            [FromRoute] long conversationId,
            [FromQuery] string keyword = "",
            [FromQuery] int limit = 20,
            [FromQuery] DateTime? cursorCreatedAt = null,
            [FromQuery] long? cursorMessageId = null)
        {
            long userId = GetUserIdFromToken();
            var result = await _messageService.SearchMessagesAsync(
                conversationId,
                userId,
                keyword,
                limit,
                cursorCreatedAt,
                cursorMessageId);

            return Success(result.Items, meta: new
            {
                result.NextCursorCreatedAt,
                result.NextCursorMessageId,
                result.HasMore,
                result.Total
            });
        }

        [HttpGet("{conversationId:long}/messages/around/{messageId:long}")]
        public async Task<IActionResult> GetMessagesAround(
            [FromRoute] long conversationId,
            [FromRoute] long messageId,
            [FromQuery] int limit = 20)
        {
            long userId = GetUserIdFromToken();
            var result = await _messageService.GetMessagesAroundAsync(
                conversationId,
                userId,
                messageId,
                limit);

            return Success(result.Items, meta: new
            {
                result.NextCursorCreatedAt,
                result.NextCursorMessageId,
                result.HasMore,
                result.NextCursorCreatedAtNewer,
                result.NextCursorMessageIdNewer,
                result.HasMoreNewer,
                result.TargetMessageId
            });
        }

        [HttpPost("{conversationId:long}/messages/media-urls")]
        public async Task<IActionResult> RefreshMediaUrls(
            [FromRoute] long conversationId,
            [FromBody] RefreshMediaUrlsRequest? request)
        {
            long userId = GetUserIdFromToken();
            var result = await _messageService.RefreshMediaUrlsAsync(
                userId,
                conversationId,
                request?.MessageIds);
            return Success(result);
        }

        [HttpPost("{conversationId:long}/presigned-url")]
        public async Task<IActionResult> GetPresignURL(
            [FromRoute] long conversationId,
            [FromBody] RequestFileUpload request)
        {
            long userId = GetUserIdFromToken();
            var result = await _messageService.GetPresignUpload(
                userId,
                conversationId,
                request.FileName,
                request.ContentType,
                request.FileSize);
            return Success(result);
        }

        [HttpPost("{conversationId:long}/media")]
        public async Task<IActionResult> PostMedia(
            [FromRoute] long conversationId,
            [FromBody] ConfirmAndSendMediaMessageRequest request)
        {
            long userId = GetUserIdFromToken();
            var result = await _messageService.ConfirmUpload(
                userId,
                conversationId,
                request);
            return Success(result);
        }
    }
}