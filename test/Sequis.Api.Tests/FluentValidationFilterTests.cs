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

        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var response = Assert.IsType<ApiResponse<object?>>(badRequest.Value);
        Assert.False(nextCalled);
        Assert.Contains(response.Errors!, message => message.Key == "userName");
        Assert.Contains(response.Errors!, message => message.Key == "password");
    }
}
