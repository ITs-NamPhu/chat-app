using ChatApp.Application.DTOs.User;
using ChatApp.Application.InterfacesCommon;
using ChatApp.Application.InterfacesService;
using ChatApp.Domain.InterfacesRepo;
using ChatApp.Domain.Models;
using FluentValidation;

namespace ChatApp.Application.Features
{
    public class UserService : IUserService
    {
        private readonly IUserRepo _userRepository;
        private readonly IUserMapper _mapper;
        private readonly IValidator<UserUpdateRequestDTO> _updateValidator;
        private readonly IValidator<UserAvatarUpdateRequestDTO> _avatarValidator;
        private readonly IFileStorageService _fileStorageService;

        public UserService(
            IUserRepo userRepository,
            IUserMapper mapper,
            IValidator<UserUpdateRequestDTO> updateValidator,
            IValidator<UserAvatarUpdateRequestDTO> avatarValidator,
            IFileStorageService fileStorageService)
        {
            _userRepository = userRepository;
            _mapper = mapper;
            _updateValidator = updateValidator;
            _avatarValidator = avatarValidator;
            _fileStorageService = fileStorageService;
        }

        public async Task<UserDTO> GetUserByIdServiceAsync(long userId, long userIdFromToken)
        {
            if (userId != userIdFromToken)
            {
                throw new UnauthorizedAccessException("Bạn không có quyền truy cập thông tin người dùng này.");
            }

            var user = await _userRepository.GetUserByIdAsync(userId);
            if (user == null)
            {
                throw new KeyNotFoundException("Người dùng không tồn tại.");
            }

            return _mapper.ToUserDTO(user);
        }

        public async Task<UserUpdateResponseDTO> UpdateUserAsync(long userId, UserUpdateRequestDTO userDto)
        {
            userDto.UserId = userId;

            await ValidateAsync(_updateValidator, userDto);

            var user = await GetUserOrThrowAsync(userId);

            user.Username = userDto.Username!.Trim();
            user.FullName = userDto.FullName!.Trim();
            user.Email = userDto.Email!.Trim();

            await _userRepository.UpdateUserAsync(user);

            return _mapper.ToUserUpdateResponseDTO(user);
        }

        public async Task<UserUpdateResponseDTO> UpdateUserAvatarAsync(long userId, UserAvatarUpdateRequestDTO avatarDto)
        {
            avatarDto.UserId = userId;

            await ValidateAsync(_avatarValidator, avatarDto);

            var user = await GetUserOrThrowAsync(userId);

            user.AvatarUrl = await _fileStorageService.SaveAvatarAsync(avatarDto.Avatar);

            await _userRepository.UpdateUserAsync(user);

            return _mapper.ToUserUpdateResponseDTO(user);
        }

        private async Task<User> GetUserOrThrowAsync(long userId)
        {
            var user = await _userRepository.GetUserByIdAsync(userId);
            if (user == null)
            {
                throw new KeyNotFoundException("Người dùng không tồn tại.");
            }

            return user;
        }

        private static async Task ValidateAsync<T>(IValidator<T> validator, T request)
        {
            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                var message = string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage));
                throw new ArgumentException(message);
            }
        }
    }
}
