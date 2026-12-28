using ChatApp.Application.DTOs.User;
using FluentValidation;

namespace ChatApp.Application.Validators
{
    public class UserAvatarUpdateRequestValidator : AbstractValidator<UserAvatarUpdateRequestDTO>
    {
        private static readonly string[] AllowedAvatarExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private const long MaxAvatarSize = 5 * 1024 * 1024;

        public UserAvatarUpdateRequestValidator()
        {
            RuleFor(x => x.Avatar)
                .Cascade(CascadeMode.Stop)
                .NotNull().WithMessage("Avatar không được để trống.")
                .Must(file => AllowedAvatarExtensions.Contains(Path.GetExtension(file.FileName).ToLowerInvariant()))
                .WithMessage("Avatar chỉ chấp nhận các định dạng: .jpg, .jpeg, .png, .gif, .webp.")
                .Must(file => file.Length <= MaxAvatarSize)
                .WithMessage("Avatar không được vượt quá 5MB.");
        }
    }
}
