using ChatApp.Application.DTOs.User;
using ChatApp.Application.InterfacesCommon;
using ChatApp.Application.InterfacesService;
using ChatApp.Domain.InterfacesRepo;
using FluentValidation;

namespace ChatApp.Application.Features
{
    public class UserService : IUserService
    {
        private readonly IUserRepo _userRepository;
        private readonly IUserMapper _mapper;
        private readonly IValidator<UserUpdateRequestDTO> _updateValidator;
        private readonly IFileStorageService _fileStorageService;

        public UserService(
            IUserRepo userRepository,
            IUserMapper mapper,
            IValidator<UserUpdateRequestDTO> updateValidator,
            IFileStorageService fileStorageService)
        {
            _userRepository = userRepository;
            _mapper = mapper;
            _updateValidator = updateValidator;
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

            var validationResult = await _updateValidator.ValidateAsync(userDto);
            if (!validationResult.IsValid)
            {
                var message = string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage));
                throw new ArgumentException(message);
            }

            var user = await _userRepository.GetUserByIdAsync(userId);
            if (user == null)
            {
                throw new KeyNotFoundException("Người dùng không tồn tại.");
            }

            user.Username = userDto.Username!.Trim();
            user.FullName = userDto.FullName!.Trim();
            user.Email = userDto.Email!.Trim();

            if (userDto.AvatarUrl != null)
            {
                user.AvatarUrl = await _fileStorageService.SaveAvatarAsync(userDto.AvatarUrl);
            }

            await _userRepository.UpdateUserAsync(user);

            return _mapper.ToUserUpdateResponseDTO(user);
        }
    }
}
