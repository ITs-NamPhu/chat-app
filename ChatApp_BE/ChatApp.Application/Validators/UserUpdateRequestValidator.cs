using ChatApp.Application.DTOs.User;
using ChatApp.Domain.InterfacesRepo;
using FluentValidation;

namespace ChatApp.Application.Validators
{
    public class UserUpdateRequestValidator : AbstractValidator<UserUpdateRequestDTO>
    {
        public UserUpdateRequestValidator(IUserRepo userRepo)
        {
            RuleFor(x => x.Username)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Username không được để trống.")
                .MaximumLength(50).WithMessage("Username tối đa 50 ký tự.")
                .MustAsync(async (dto, username, cancellationToken) =>
                    !await userRepo.ExistsByUsernameAsync(username.Trim(), dto.UserId))
                .WithMessage("Username đã tồn tại.");

            RuleFor(x => x.Email)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Email không được để trống.")
                .EmailAddress().WithMessage("Email không hợp lệ.")
                .MaximumLength(100).WithMessage("Email tối đa 100 ký tự.")
                .MustAsync(async (dto, email, cancellationToken) =>
                    !await userRepo.ExistsByEmailAsync(email.Trim(), dto.UserId))
                .WithMessage("Email đã tồn tại.");

            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("FullName không được để trống.")
                .MaximumLength(100).WithMessage("FullName tối đa 100 ký tự.");
        }
    }
}
