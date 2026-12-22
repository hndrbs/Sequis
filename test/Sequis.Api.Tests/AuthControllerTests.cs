using System;
using System.Threading;
using Sequis.Api.Controllers;
using Sequis.Application.Interfaces;

namespace Sequis.Api.Tests;

public sealed class AuthControllerTests
{
    [Fact]
    public async Task Register_returns_created_response_with_user()
    {
        var controller = new AuthController(new StubAuthService());

        var result = await controller.Register(
            new RegisterRequest { UserName = "alice", Password = "a-strong-password" },
            CancellationToken.None);

        var created = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(201, created.StatusCode);
        var response = Assert.IsType<ApiResponse<RegisteredUser>>(created.Value);
        Assert.Null(response.Errors);
        var user = Assert.IsType<RegisteredUser>(response.Data);
        Assert.Equal("alice", user.UserName);
        Assert.NotEqual(Guid.Empty, user.Id);
    }

    [Fact]
    public async Task Login_returns_token_response()
    {
        var controller = new AuthController(new StubAuthService());

        var result = await controller.Login(
            new LoginRequest { UserName = "alice", Password = "a-strong-password" },
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.IsType<ApiResponse<AuthTokens>>(ok.Value);
    }

    [Fact]
    public async Task Refresh_returns_rotated_token_response()
    {
        var controller = new AuthController(new StubAuthService());

        var result = await controller.Refresh(
            new RefreshTokenRequest { RefreshToken = "refresh-token" },
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.IsType<ApiResponse<AuthTokens>>(ok.Value);
    }

    [Fact]
    public async Task Logout_returns_no_content()
    {
        var controller = new AuthController(new StubAuthService());

        var result = await controller.Logout(
            new LogoutRequest { RefreshToken = "refresh-token" },
            CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
    }

    private sealed class StubAuthService : IAuthService
    {
        public Task<RegisteredUser> RegisterAsync(
            string userName,
            string password,
            CancellationToken cancellationToken) =>
            Task.FromResult(new RegisteredUser(Guid.NewGuid(), userName));

        public Task<AuthTokens> LoginAsync(
            string userName,
            string password,
            CancellationToken cancellationToken) =>
            Task.FromResult(CreateTokens(userName));

        public Task<AuthTokens> RefreshAsync(
            string refreshToken,
            CancellationToken cancellationToken) =>
            Task.FromResult(CreateTokens("alice"));

        public Task LogoutAsync(string refreshToken, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        private static AuthTokens CreateTokens(string userName) =>
            new(
                Guid.NewGuid(),
                userName,
                "access-token",
                DateTimeOffset.UtcNow.AddMinutes(5),
                "refresh-token",
                DateTimeOffset.UtcNow.AddDays(7));
    }
}
