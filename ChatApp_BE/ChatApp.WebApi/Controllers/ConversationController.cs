using ChatApp.Application.DTOs.Conversation;
using ChatApp.Application.InterfacesService;
using ChatApp.Application.Share;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatApp.WebApi.Controllers
{
    [Route("api/conversations")]
    [Authorize(Roles = AppRoles.AdminOrMember)]
    [ApiController]
    public class ConversationController : CustomControllerBase
    {
        private readonly IConversationService _conversationService;

        public ConversationController(IConversationService conversationService)
        {
            _conversationService = conversationService;
        }

        [HttpGet("recent")]
        public async Task<IActionResult> GetRecentConversations(
            [FromQuery] int limit = 10,
            [FromQuery] DateTime? cursorUpdatedAt = null,
            [FromQuery] long? cursorConversationId = null)
        {
            var userId = GetUserIdFromToken();
            var result = await _conversationService.GetRecentConversationsAsync(
                userId,
                limit,
                cursorUpdatedAt,
                cursorConversationId);

            return Success(result.Items, meta: new
            {
                result.NextCursorUpdatedAt,
                result.NextCursorConversationId,
                result.HasMore
            });
        }

        [HttpGet("{conversationId:long}")]
        public async Task<IActionResult> GetConversationById(long conversationId)
        {
            var userId = GetUserIdFromToken();
            var result = await _conversationService.GetConversationById(conversationId, userId);
            return Success(result);
        }

        [HttpGet("{conversationId:long}/summary")]
        public async Task<IActionResult> GetConversationSummary(long conversationId)
        {
            var userId = GetUserIdFromToken();
            var result = await _conversationService.GetConversationSummaryAsync(conversationId, userId);
            return Success(result);
        }

        [HttpGet("search/conversation")]
        public async Task<IActionResult> SearchConversation(
            [FromQuery] string? keyWord = null,
            [FromQuery] bool convName = false,
            [FromQuery] bool fullName = false,
            [FromQuery] bool stranger = false,
            [FromQuery] int limit = 10,
            [FromQuery] DateTime? cursorUpdatedAt = null,
            [FromQuery] long? cursorConversationId = null,
            [FromQuery] long? cursorUserId = null)
        {
            var userId = GetUserIdFromToken();

            // Gọi service search conversation/stranger (trả item gọn: id + name + avatar).
            var result = await _conversationService.SearchConversationsAsync(
                userId,
                keyWord,
                convName,
                fullName,
                stranger,
                limit,
                cursorUpdatedAt,
                cursorConversationId,
                cursorUserId);

            return Success(result.Items, meta: new
            {
                result.NextCursorUpdatedAt,
                result.NextCursorConversationId,
                result.NextCursorUserId,
                result.HasMore
            });
        }

        // Tạo hoặc lấy hội thoại 1-1 với người lạ.
        [HttpPost("direct")]
        public async Task<IActionResult> CreateDirectConversation([FromBody] CreateDirectConversationRequest request)
        {
            var userId = GetUserIdFromToken();
            var result = await _conversationService.CreateOrGetDirectConversationAsync(userId, request.TargetUserId);
            return Success(result);
        }
    }
}
