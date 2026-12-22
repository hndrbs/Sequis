using System;
using System.Threading;
using Sequis.Api.Controllers;
using Sequis.Application.Interfaces;

namespace Sequis.Api.Tests;

public sealed class AuthControllerTests
{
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
