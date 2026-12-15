using Microsoft.AspNetCore.Mvc;
using ChatApp.Application.Common;
using System.Security.Claims;

namespace ChatApp.WebApi.Controllers
{
    public class CustomControllerBase : ControllerBase
    {
        protected IActionResult Success<T>(T data, string message = "Success", object? meta = null)
        {
            return Ok(ApiResponse<T>.Success(data, message, meta));
        }

        protected ActionResult Failure<T>(
            int errorCode, string errorMessage, int statusCode = 400)
        {
            return StatusCode(statusCode, ApiResponse<T>.Fail(errorCode, errorMessage));
        }

        protected long GetUserIdFromToken()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("userId");
            if (userIdClaim == null || !long.TryParse(userIdClaim.Value, out var userId))
            {
                throw new UnauthorizedAccessException("Hệ thống không thể xác thực thông tin người dùng, vui lòng đăng nhập lại.");
            }

            return userId;
        }
    }
}