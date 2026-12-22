using System;
using Sequis.Application.Exceptions;
using Sequis.Domain;

namespace Sequis.Api.Tests;

public sealed class ApiExceptionFilterTests
{
    public static TheoryData<Exception, int, string> Mappings => new()
    {
        { new DuplicateApplicationNumberException(), 409, "applicationNumber" },
        {
            new InvalidApplicationStatusTransitionException(
                ApplicationStatus.Submitted,
                ApplicationStatus.Approved),
            400,
            "status"
        },
        { new ApplicationNotFoundException(), 404, "id" },
        { new ApplicationImageNotFoundException(), 404, "imageId" },
        { new UnsupportedImageFormatException(), 400, "file" },
        { new ImageTooLargeException(), 413, "file" },
        { new DuplicateUserNameException(), 409, "userName" },
        { new InvalidCredentialsException(), 401, "credentials" },
        { new InvalidRefreshTokenException(), 401, "refreshToken" },
        { new UnauthorizedAccessException(), 401, "user" }
    };

    [Theory]
    [MemberData(nameof(Mappings))]
    public void Known_exception_is_mapped_to_problem_details(
        Exception exception,
        int expectedStatusCode,
        string expectedKey)
    {
        var context = CreateContext(exception);

        new ApiExceptionFilter().OnException(context);

        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(expectedStatusCode, result.StatusCode);
        Assert.True(context.ExceptionHandled);
        Assert.Contains("application/problem+json", result.ContentTypes);
        var problem = Assert.IsType<ValidationProblemDetails>(result.Value);
        Assert.Equal(expectedStatusCode, problem.Status);
        Assert.Equal(exception.Message, problem.Detail);
        Assert.NotNull(problem.Type);
        Assert.Contains(expectedKey, problem.Errors.Keys);
        Assert.Equal(exception.Message, Assert.Single(problem.Errors[expectedKey]));
    }

    [Fact]
    public void Unknown_exception_is_not_handled()
    {
        var context = CreateContext(new InvalidOperationException("Unexpected failure."));

        new ApiExceptionFilter().OnException(context);

        Assert.Null(context.Result);
        Assert.False(context.ExceptionHandled);
    }

    private static ExceptionContext CreateContext(Exception exception) =>
        new(
            new ActionContext(
                new DefaultHttpContext(),
                new RouteData(),
                new ActionDescriptor()),
            [])
        {
            Exception = exception
        };
}
