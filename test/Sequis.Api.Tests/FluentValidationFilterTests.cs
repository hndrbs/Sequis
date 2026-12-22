namespace Sequis.Api.Tests;

public sealed class FluentValidationFilterTests
{
    [Fact]
    public async Task Invalid_request_returns_common_validation_response()
    {
        await using var services = new ServiceCollection()
            .AddValidatorsFromAssemblyContaining<RegisterRequestValidator>()
            .AddScoped<FluentValidationFilter>()
            .BuildServiceProvider();
        var context = new ActionExecutingContext(
            new ActionContext(
                new DefaultHttpContext { RequestServices = services },
                new RouteData(),
                new ActionDescriptor()),
            [],
            new Dictionary<string, object?>
            {
                ["request"] = new RegisterRequest
                {
                    UserName = "ab",
                    Password = "short"
                }
            },
            controller: new object());
        var filter = services.GetRequiredService<FluentValidationFilter>();
        var nextCalled = false;

        await filter.OnActionExecutionAsync(
            context,
            () =>
            {
                nextCalled = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

        var badRequest = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);
        Assert.Contains("application/problem+json", badRequest.ContentTypes);
        var problem = Assert.IsType<ValidationProblemDetails>(badRequest.Value);
        Assert.False(nextCalled);
        Assert.Equal(400, problem.Status);
        Assert.Equal("One or more validation errors occurred.", problem.Title);
        Assert.Contains("userName", problem.Errors.Keys);
        Assert.Contains("password", problem.Errors.Keys);
    }
}
