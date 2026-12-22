using FluentValidation;
using Sequis.Application.Dto;

namespace Sequis.Application.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(request => request.UserName)
            .NotEmpty()
            .MaximumLength(50);
        RuleFor(request => request.Password)
            .NotEmpty()
            .MaximumLength(128);
    }
}
