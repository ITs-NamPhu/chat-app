using Microsoft.AspNetCore.Mvc;
using ChatApp.Application.InterfacesService;
using ChatApp.Application.DTOs.User;
using Microsoft.AspNetCore.Authorization;

namespace ChatApp.WebApi.Controllers
{
    [Route("api/v1/[controller]")]
    // [Authorize(Roles = AppRoles.AdminOrMember)]
    [ApiController]
    public class UserController : CustomControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpPut("{userId}")]
        public async Task<IActionResult> UpdateUser([FromRoute] long userId, [FromBody] UserUpdateRequestDTO userDto)
        {
            long userIdFromToken = GetUserIdFromToken();

            if (userIdFromToken != userId)
            {
                return Unauthorized($"Bạn không có quyền cập nhật thông tin {userId} này.");
            }

            var updatedUser = await _userService.UpdateUserAsync(userIdFromToken, userDto);
            return Success(updatedUser);
        }

        [HttpPut("{userId}/avatar")]
        public async Task<IActionResult> UpdateUserAvatar([FromRoute] long userId, [FromForm] UserAvatarUpdateRequestDTO avatarDto)
        {
            long userIdFromToken = GetUserIdFromToken();

            if (userIdFromToken != userId)
            {
                return Unauthorized($"Bạn không có quyền cập nhật thông tin {userId} này.");
            }

            var updatedUser = await _userService.UpdateUserAvatarAsync(userIdFromToken, avatarDto);
            return Success(updatedUser);
        }

        [HttpGet("{userId}")]
        public async Task<IActionResult> GetUser([FromRoute] long userId)
        {
            var userIdFromToken = GetUserIdFromToken();
            var user = await _userService.GetUserByIdServiceAsync(userId, userIdFromToken);
            if (user == null)
            {
                return NotFound("Người dùng không tồn tại.");
            }
            return Success(user);
        }


    }
}
