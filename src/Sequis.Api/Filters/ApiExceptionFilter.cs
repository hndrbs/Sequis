using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sequis.Api.Contracts;
using Sequis.Application.Exceptions;

namespace Sequis.Api.Filters;

public sealed class ApiExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (Map(context.Exception) is not { } error)
        {
            return;
        }

        context.Result = new ObjectResult(
            ApiResponse<object?>.Failure(
                [new ApiMessage(error.Key, [context.Exception.Message])]))
        {
            StatusCode = error.StatusCode
        };
        context.ExceptionHandled = true;
    }

    private static (int StatusCode, string Key)? Map(Exception exception) =>
        exception switch
        {
            DuplicateApplicationNumberException =>
                (StatusCodes.Status409Conflict, "applicationNumber"),
            DuplicateUserNameException =>
                (StatusCodes.Status409Conflict, "userName"),
            InvalidCredentialsException =>
                (StatusCodes.Status401Unauthorized, "credentials"),
            InvalidRefreshTokenException =>
                (StatusCodes.Status401Unauthorized, "refreshToken"),
            _ => null
        };
}
