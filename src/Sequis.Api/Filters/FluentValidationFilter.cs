using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sequis.Api.Contracts;

namespace Sequis.Api.Filters;

public sealed class FluentValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var failures = new List<ValidationFailure>();
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
            {
                continue;
            }

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is not IValidator validator)
            {
                continue;
            }

            var result = await validator.ValidateAsync(
                new ValidationContext<object>(argument),
                context.HttpContext.RequestAborted);
            if (!result.IsValid)
            {
                failures.AddRange(result.Errors);
            }
        }

        if (failures.Count > 0)
        {
            var messages = failures
                .GroupBy(failure => string.IsNullOrWhiteSpace(failure.PropertyName)
                    ? "request"
                    : char.ToLowerInvariant(failure.PropertyName[0]) + failure.PropertyName[1..])
                .Select(group => new ApiMessage(
                    group.Key,
                    group.Select(failure => failure.ErrorMessage).ToArray()))
                .ToArray();

            context.Result = new BadRequestObjectResult(
                ApiResponse<object?>.Failure(messages));
            return;
        }

        await next();
    }
}
