using FluentValidation;
using Sequis.Application.Dto;

namespace Sequis.Application.Validators;

public sealed class UpdateInsuranceApplicationRequestValidator
    : AbstractValidator<UpdateInsuranceApplicationRequest>
{
    public UpdateInsuranceApplicationRequestValidator()
    {
        RuleFor(request => request.ApplicationNumber)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(request => request.CustomerName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(request => request.ProductCode)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(request => request.Premium)
            .GreaterThan(0m);
    }
}
