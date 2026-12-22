using System;
using System.Threading;
using Sequis.Api.Controllers;
using Sequis.Application.Exceptions;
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

    [Fact]
    public async Task Register_returns_conflict_when_user_name_exists()
    {
        var controller = new AuthController(new StubAuthService
        {
            RegisterException = new DuplicateUserNameException()
        });

        var result = await controller.Register(
            new RegisterRequest { UserName = "alice", Password = "a-strong-password" },
            CancellationToken.None);

        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object?>>(conflict.Value);
        Assert.Equal("userName", Assert.Single(response.Errors!).Key);
    }

    [Fact]
    public async Task Login_returns_unauthorized_when_credentials_are_invalid()
    {
        var controller = new AuthController(new StubAuthService
        {
            LoginException = new InvalidCredentialsException()
        });

        var result = await controller.Login(
            new LoginRequest { UserName = "alice", Password = "a-strong-password" },
            CancellationToken.None);

        var unauthorized = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object?>>(unauthorized.Value);
        Assert.Equal("credentials", Assert.Single(response.Errors!).Key);
    }

    [Fact]
    public async Task Refresh_returns_unauthorized_when_refresh_token_is_invalid()
    {
        var controller = new AuthController(new StubAuthService
        {
            RefreshException = new InvalidRefreshTokenException()
        });

        var result = await controller.Refresh(
            new RefreshTokenRequest { RefreshToken = "expired-token" },
            CancellationToken.None);

        var unauthorized = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object?>>(unauthorized.Value);
        Assert.Equal("refreshToken", Assert.Single(response.Errors!).Key);
    }

    private sealed class StubAuthService : IAuthService
    {
        public Exception? RegisterException { get; init; }
        public Exception? LoginException { get; init; }
        public Exception? RefreshException { get; init; }

        public Task<RegisteredUser> RegisterAsync(
            string userName,
            string password,
            CancellationToken cancellationToken) =>
            RegisterException is null
                ? Task.FromResult(new RegisteredUser(Guid.NewGuid(), userName))
                : Task.FromException<RegisteredUser>(RegisterException);

        public Task<AuthTokens> LoginAsync(
            string userName,
            string password,
            CancellationToken cancellationToken) =>
            LoginException is null
                ? Task.FromResult(CreateTokens(userName))
                : Task.FromException<AuthTokens>(LoginException);

        public Task<AuthTokens> RefreshAsync(
            string refreshToken,
            CancellationToken cancellationToken) =>
            RefreshException is null
                ? Task.FromResult(CreateTokens("alice"))
                : Task.FromException<AuthTokens>(RefreshException);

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
