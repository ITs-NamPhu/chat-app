using ChatApp.Application.DTOs.Auth;
using FluentValidation;

namespace ChatApp.Application.Validators
{
    public class RegisterRequestValidator : AbstractValidator<RegisterRequestDTO>
    {
        public RegisterRequestValidator()
        {
            RuleFor(x => x.Username)
                .NotEmpty().WithMessage("Username không được để trống.")
                .MaximumLength(50).WithMessage("Username tối đa 50 ký tự.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password không được để trống.")
                .MinimumLength(6).WithMessage("Password tối thiểu 6 ký tự.");

            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("FullName không được để trống.")
                .MaximumLength(100).WithMessage("FullName tối đa 100 ký tự.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email không được để trống.")
                .EmailAddress().WithMessage("Email không hợp lệ.")
                .MaximumLength(100).WithMessage("Email tối đa 100 ký tự.");
        }
    }
}
