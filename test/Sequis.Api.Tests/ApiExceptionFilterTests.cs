using System;
using Sequis.Application.Exceptions;

namespace Sequis.Api.Tests;

public sealed class ApiExceptionFilterTests
{
    public static TheoryData<Exception, int, string> Mappings => new()
    {
        { new DuplicateApplicationNumberException(), 409, "applicationNumber" },
        { new DuplicateUserNameException(), 409, "userName" },
        { new InvalidCredentialsException(), 401, "credentials" },
        { new InvalidRefreshTokenException(), 401, "refreshToken" }
    };

    [Theory]
    [MemberData(nameof(Mappings))]
    public void Known_exception_is_mapped_to_common_error_response(
        Exception exception,
        int expectedStatusCode,
        string expectedKey)
    {
        var context = CreateContext(exception);

        new ApiExceptionFilter().OnException(context);

        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(expectedStatusCode, result.StatusCode);
        Assert.True(context.ExceptionHandled);
        var response = Assert.IsType<ApiResponse<object?>>(result.Value);
        var message = Assert.Single(response.Errors!);
        Assert.Equal(expectedKey, message.Key);
        Assert.Equal(exception.Message, Assert.Single(message.Messages));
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
