using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sequis.Application.Exceptions;
using Sequis.Domain;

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
            InvalidApplicationStatusTransitionException => (
                StatusCodes.Status400BadRequest,
                "status",
                "Bad Request",
                "https://tools.ietf.org/html/rfc9110#section-15.5.1"),
            ApplicationNotFoundException => (
                StatusCodes.Status404NotFound,
                "id",
                "Not Found",
                "https://tools.ietf.org/html/rfc9110#section-15.5.5"),
            ApplicationImageNotFoundException => (
                StatusCodes.Status404NotFound,
                "imageId",
                "Not Found",
                "https://tools.ietf.org/html/rfc9110#section-15.5.5"),
            UnsupportedImageFormatException => (
                StatusCodes.Status400BadRequest,
                "file",
                "Bad Request",
                "https://tools.ietf.org/html/rfc9110#section-15.5.1"),
            ImageTooLargeException => (
                StatusCodes.Status413PayloadTooLarge,
                "file",
                "Payload Too Large",
                "https://tools.ietf.org/html/rfc9110#section-15.5.14"),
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
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "user",
                "Unauthorized",
                "https://tools.ietf.org/html/rfc9110#section-15.5.2"),
            _ => null
        };
}
