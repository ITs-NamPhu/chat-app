using ChatApp.Application.DTOs.Auth;
using ChatApp.Application.InterfacesCommon;
using ChatApp.Application.InterfacesService;
using ChatApp.Domain.Enums;
using ChatApp.Domain.Models;
using ChatApp.Domain.InterfacesRepo;
using ChatApp.Application.Share.CustomException;
using FluentValidation;
using System.Security.Cryptography;

namespace ChatApp.Application.Features
{
    public class AuthService : IAuthService
    {
        private readonly IAuthRepo _userRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenGenerator _tokenGenerator;
        private readonly IValidator<RegisterRequestDTO> _registerValidator;
        private readonly IRefreshTokenHasher _refreshTokenHasher;
        private readonly IRefreshTokenSettings _refreshTokenSettings;
        private readonly IAuthMapper _mapper;

        public AuthService(
            IAuthRepo userRepository,
            IPasswordHasher passwordHasher,
            IJwtTokenGenerator tokenGenerator,
            IValidator<RegisterRequestDTO> registerValidator,
            IRefreshTokenHasher refreshTokenHasher,
            IRefreshTokenSettings refreshTokenSettings,
            IAuthMapper mapper)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
            _tokenGenerator = tokenGenerator;
            _registerValidator = registerValidator;
            _refreshTokenHasher = refreshTokenHasher;
            _refreshTokenSettings = refreshTokenSettings;
            _mapper = mapper;
        }

        public async Task<AuthResponseDTO> Login(AuthRequestDTO request)
        {
            var user = await _userRepository.GetUserAuth(request.Username);

            if (user == null || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
            {
                throw new UnauthorizedException("Sai tài khoản hoặc mật khẩu.");
            }

            var token = _tokenGenerator.GenerateToken(user);
            var rawRefreshToken = GenerateRawRefreshToken();

            await _userRepository.CreateRefreshTokenAsync(new RefreshToken
            {
                UserID = user.UserID,
                TokenHash = _refreshTokenHasher.Hash(rawRefreshToken),
                ExpiresAt = DateTime.UtcNow.Add(_refreshTokenSettings.RefreshTokenLifetime)
            });

            return _mapper.ToAuthResponseDTO(user, token, rawRefreshToken);
        }

        public async Task<AuthResponseDTO> RefreshTokenAsync(RefreshTokenRequestDTO request)
        {
            var rawToken = request.RefreshToken;
            if (string.IsNullOrWhiteSpace(rawToken))
            {
                throw new UnauthorizedException("Refresh token không hợp lệ.");
            }

            var stored_refreshToken = await _userRepository.GetRefreshTokenByHashAsync(_refreshTokenHasher.Hash(rawToken));
            if (stored_refreshToken == null)
            {
                throw new UnauthorizedException("Refresh token không hợp lệ.");
            }

            var now = DateTime.UtcNow;

            if (stored_refreshToken.ExpiresAt <= now)
            {
                throw new UnauthorizedException("Xác thực không thành công do quá thời hạn, vui lòng đăng nhập lại.");
            }

            if (stored_refreshToken.RevokedAt != null || stored_refreshToken.IsRevoked)
            {
                // Phát hiện reuse token đã bị thu hồi: coi như bị đánh cắp,
                // thu hồi toàn bộ token còn hiệu lực của user.
                await _userRepository.RevokeAllActiveRefreshTokensAsync(stored_refreshToken.UserID, now);
                throw new UnauthorizedException("Mã đăng nhập đã bị thu hồi. Vui lòng đăng nhập lại.");
            }

            var newRawToken = GenerateRawRefreshToken();
            var rotated = await _userRepository.RotateRefreshTokenAsync(
                stored_refreshToken.RefreshTokenID,
                _refreshTokenHasher.Hash(newRawToken),
                now.Add(_refreshTokenSettings.RefreshTokenLifetime),
                now);

            if (rotated == null)
            {
                await _userRepository.RevokeAllActiveRefreshTokensAsync(stored_refreshToken.UserID, now);
                throw new UnauthorizedException("Refresh token không còn hiệu lực.");
            }

            var user = await _userRepository.GetUserById(stored_refreshToken.UserID);
            if (user == null)
            {
                await _userRepository.RevokeAllActiveRefreshTokensAsync(stored_refreshToken.UserID, now);
                throw new UnauthorizedException("Không tìm thấy người dùng.");
            }

            return _mapper.ToAuthResponseDTO(user, _tokenGenerator.GenerateToken(user), newRawToken);
        }

        public async Task<bool> RegisterAsync(RegisterRequestDTO request)
        {
            var validationResult = await _registerValidator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                var message = string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage));
                throw new ArgumentException(message);
            }

            var username = request.Username!.Trim();
            var email = request.Email!.Trim();

            if (await _userRepository.ExistsByUsername(username))
            {
                throw new ArgumentException("Username đã tồn tại.");
            }

            if (await _userRepository.ExistsByEmail(email))
            {
                throw new ArgumentException("Email đã tồn tại.");
            }

            var user = new User
            {
                Username = username,
                PasswordHash = _passwordHasher.HashPassword(request.Password!),
                SystemRole = SystemRole.Member,
                FullName = request.FullName!.Trim(),
                Email = email,
                AvatarUrl = null,
                StatusMessage = 0,
                IsOnline = false,
                VersionToken = 0,
                LastSeenAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            await _userRepository.AddUser(user);

            return true;
        }

        public async Task LogoutAsync(long userId, string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                throw new UnauthorizedException("Refresh token không hợp lệ.");
            }

            var revoked = await _userRepository.RevokeRefreshTokenOnLogoutAsync(
                userId, _refreshTokenHasher.Hash(refreshToken), DateTime.UtcNow);

            if (!revoked)
            {
                throw new UnauthorizedException("Refresh token không hợp lệ.");
            }
        }

        private static string GenerateRawRefreshToken()
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        }
    }
}
