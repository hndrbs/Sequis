using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sequis.Application.Exceptions;

namespace Sequis.Api.Filters;

public sealed class ApiExceptionFilter : IExceptionFilter
{
    private const string ProblemJsonContentType = "application/problem+json";

    public void OnException(ExceptionContext context)
    {
        if (Map(context.Exception) is not { } error)
        {
            return;
        }

        var problem = new ValidationProblemDetails(
            new Dictionary<string, string[]>
            {
                [error.Key] = [context.Exception.Message]
            })
        {
            Type = error.Type,
            Title = error.Title,
            Status = error.StatusCode,
            Detail = context.Exception.Message,
            Instance = context.HttpContext.Request.Path
        };
        var result = new ObjectResult(problem) { StatusCode = error.StatusCode };
        result.ContentTypes.Add(ProblemJsonContentType);
        context.Result = result;
        context.ExceptionHandled = true;
    }

    private static (int StatusCode, string Key, string Title, string Type)? Map(Exception exception) =>
        exception switch
        {
            DuplicateApplicationNumberException => (
                StatusCodes.Status409Conflict,
                "applicationNumber",
                "Conflict",
                "https://tools.ietf.org/html/rfc9110#section-15.5.10"),
            DuplicateUserNameException => (
                StatusCodes.Status409Conflict,
                "userName",
                "Conflict",
                "https://tools.ietf.org/html/rfc9110#section-15.5.10"),
            InvalidCredentialsException => (
                StatusCodes.Status401Unauthorized,
                "credentials",
                "Unauthorized",
                "https://tools.ietf.org/html/rfc9110#section-15.5.2"),
            InvalidRefreshTokenException => (
                StatusCodes.Status401Unauthorized,
                "refreshToken",
                "Unauthorized",
                "https://tools.ietf.org/html/rfc9110#section-15.5.2"),
            _ => null
        };
}
