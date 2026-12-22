using FluentValidation;
using Sequis.Application.Dto;

namespace Sequis.Application.Validators;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(request => request.UserName)
            .NotEmpty()
            .Length(3, 50)
            .Matches(@"^[A-Za-z0-9._-]+$")
            .WithMessage("User name may contain only letters, digits, dots, underscores, or hyphens.");

        RuleFor(request => request.Password)
            .NotEmpty()
            .Length(8, 128)
            .Matches("[A-Za-z]")
            .WithMessage("Password must contain at least one letter.")
            .Matches("[0-9]")
            .WithMessage("Password must contain at least one digit.");
    }
}
