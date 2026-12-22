using Sequis.Application.Interfaces;
using Sequis.Application.Exceptions;
using Sequis.Application.Dto;
using Sequis.Application.Services;
using Sequis.Domain;

namespace Sequis.Application.Tests;

public sealed class AuthServiceTests
{
    [Fact]
    public async Task RegisterAsync_creates_user_without_issuing_tokens()
    {
        var fixture = new AuthFixture();

        var result = await fixture.Service.RegisterAsync(
            "  Alice ",
            "a-strong-password",
            CancellationToken.None);

        var user = Assert.Single(fixture.Repository.Users);
        Assert.Equal("Alice", user.UserName);
        Assert.Equal("hashed:a-strong-password", user.PasswordHash);
        Assert.Equal(AuthFixture.Now, user.CreatedAt);
        Assert.Equal(user.Id, result.Id);
        Assert.Equal("Alice", result.UserName);
        Assert.Empty(fixture.Repository.Tokens);

        var login = await fixture.Service.LoginAsync(
            "alice",
            "a-strong-password",
            CancellationToken.None);
        Assert.Equal(user.Id, login.UserId);
        Assert.Equal("refresh-1", login.RefreshToken);
    }

    [Fact]
    public async Task RegisterAsync_rejects_duplicate_user_names_case_insensitively()
    {
        var fixture = new AuthFixture();
        await fixture.Service.RegisterAsync(
            "Alice",
            "a-strong-password",
            CancellationToken.None);

        await Assert.ThrowsAsync<DuplicateUserNameException>(() =>
            fixture.Service.RegisterAsync(
                "alice",
                "another-strong-password",
                CancellationToken.None));
    }

    [Fact]
    public async Task LoginAsync_is_case_insensitive_and_rejects_wrong_password()
    {
        var fixture = new AuthFixture();
        await fixture.Service.RegisterAsync(
            "Alice",
            "a-strong-password",
            CancellationToken.None);

        var result = await fixture.Service.LoginAsync(
            "ALICE",
            "a-strong-password",
            CancellationToken.None);

        Assert.Equal("Alice", result.UserName);
        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            fixture.Service.LoginAsync(
                "alice",
                "incorrect-password",
                CancellationToken.None));
    }

    [Fact]
    public async Task LoginAsync_uses_identical_errors_for_wrong_password_and_unknown_user()
    {
        var fixture = new AuthFixture();
        await fixture.Service.RegisterAsync(
            "Alice",
            "a-strong-password",
            CancellationToken.None);

        var wrongPassword = await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            fixture.Service.LoginAsync(
                "Alice",
                "incorrect-password",
                CancellationToken.None));
        var unknownUser = await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            fixture.Service.LoginAsync(
                "nobody",
                "a-strong-password",
                CancellationToken.None));

        Assert.Equal(wrongPassword.Message, unknownUser.Message);
        Assert.Empty(fixture.Repository.Tokens);
    }

    [Fact]
    public async Task RefreshAsync_rotates_refresh_token_and_rejects_reuse()
    {
        var fixture = new AuthFixture();
        var initial = await fixture.RegisterAndLoginAsync();

        var refreshed = await fixture.Service.RefreshAsync(
            initial.RefreshToken,
            CancellationToken.None);

        Assert.Equal("refresh-2", refreshed.RefreshToken);
        Assert.NotEqual(initial.RefreshToken, refreshed.RefreshToken);
        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() =>
            fixture.Service.RefreshAsync(initial.RefreshToken, CancellationToken.None));
    }

    [Fact]
    public async Task RefreshAsync_reuse_revokes_all_refresh_tokens_for_user()
    {
        var fixture = new AuthFixture();
        var initial = await fixture.RegisterAndLoginAsync();
        await fixture.Service.RefreshAsync(initial.RefreshToken, CancellationToken.None);
        var secondSession = await fixture.Service.LoginAsync(
            "Alice",
            "a-strong-password",
            CancellationToken.None);

        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() =>
            fixture.Service.RefreshAsync(initial.RefreshToken, CancellationToken.None));

        Assert.All(fixture.Repository.Tokens, token => Assert.NotNull(token.RevokedAt));
        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() =>
            fixture.Service.RefreshAsync(secondSession.RefreshToken, CancellationToken.None));
    }

    [Fact]
    public async Task RefreshAsync_rejects_unknown_and_empty_tokens()
    {
        var fixture = new AuthFixture();

        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() =>
            fixture.Service.RefreshAsync("unknown-token", CancellationToken.None));
        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() =>
            fixture.Service.RefreshAsync(" ", CancellationToken.None));
    }

    [Fact]
    public async Task LogoutAsync_revokes_refresh_token()
    {
        var fixture = new AuthFixture();
        var initial = await fixture.RegisterAndLoginAsync();

        await fixture.Service.LogoutAsync(initial.RefreshToken, CancellationToken.None);

        Assert.NotNull(Assert.Single(fixture.Repository.Tokens).RevokedAt);
        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() =>
            fixture.Service.RefreshAsync(initial.RefreshToken, CancellationToken.None));
    }

    [Fact]
    public async Task LogoutAsync_is_idempotent()
    {
        var fixture = new AuthFixture();
        var initial = await fixture.RegisterAndLoginAsync();

        await fixture.Service.LogoutAsync(initial.RefreshToken, CancellationToken.None);
        var revokedAt = Assert.Single(fixture.Repository.Tokens).RevokedAt;
        await fixture.Service.LogoutAsync(initial.RefreshToken, CancellationToken.None);
        await fixture.Service.LogoutAsync("unknown-token", CancellationToken.None);

        Assert.Equal(revokedAt, Assert.Single(fixture.Repository.Tokens).RevokedAt);
    }

    [Fact]
    public async Task RefreshAsync_rejects_expired_tokens()
    {
        var fixture = new AuthFixture();
        var initial = await fixture.RegisterAndLoginAsync();
        fixture.Repository.Tokens[0].ExpiresAt = AuthFixture.Now.AddSeconds(-1);

        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() =>
            fixture.Service.RefreshAsync(initial.RefreshToken, CancellationToken.None));
    }

    private sealed class AuthFixture
    {
        public static readonly DateTimeOffset Now =
            new(2026, 12, 22, 3, 0, 0, TimeSpan.Zero);

        public InMemoryAuthRepository Repository { get; } = new();
        public AuthService Service { get; }

        public AuthFixture()
        {
            Service = new AuthService(
                Repository,
                new FakePasswordService(),
                new FakeTokenService(),
                new FixedTimeProvider(Now));
        }

        public async Task<AuthTokens> RegisterAndLoginAsync()
        {
            await Service.RegisterAsync(
                "Alice",
                "a-strong-password",
                CancellationToken.None);
            return await Service.LoginAsync(
                "Alice",
                "a-strong-password",
                CancellationToken.None);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class InMemoryAuthRepository : IAuthRepository
    {
        public List<User> Users { get; } = [];
        public List<RefreshToken> Tokens { get; } = [];

        public Task<bool> UserNameExistsAsync(
            string userName,
            CancellationToken cancellationToken) =>
            Task.FromResult(Users.Any(user =>
                string.Equals(user.UserName, userName, StringComparison.OrdinalIgnoreCase)));

        public Task<User?> FindUserAsync(
            string userName,
            CancellationToken cancellationToken) =>
            Task.FromResult(Users.SingleOrDefault(user =>
                string.Equals(user.UserName, userName, StringComparison.OrdinalIgnoreCase)));

        public Task AddUserAsync(User user, CancellationToken cancellationToken)
        {
            Users.Add(user);
            return Task.CompletedTask;
        }

        public Task AddRefreshTokenAsync(
            RefreshToken refreshToken,
            CancellationToken cancellationToken)
        {
            Tokens.Add(refreshToken);
            return Task.CompletedTask;
        }

        public Task<RefreshToken?> FindRefreshTokenAsync(
            string tokenHash,
            CancellationToken cancellationToken)
        {
            var token = Tokens.SingleOrDefault(item => item.TokenHash == tokenHash);
            if (token is not null)
            {
                token.User = Users.Single(user => user.Id == token.UserId);
            }

            return Task.FromResult(token);
        }

        public Task<bool> RevokeRefreshTokenAsync(
            string tokenHash,
            DateTimeOffset revokedAt,
            CancellationToken cancellationToken)
        {
            var token = Tokens.SingleOrDefault(item =>
                item.TokenHash == tokenHash && item.RevokedAt is null);
            if (token is null)
            {
                return Task.FromResult(false);
            }

            token.RevokedAt = revokedAt;
            return Task.FromResult(true);
        }

        public Task<bool> RotateRefreshTokenAsync(
            string currentTokenHash,
            DateTimeOffset now,
            RefreshToken replacement,
            CancellationToken cancellationToken)
        {
            var current = Tokens.SingleOrDefault(item =>
                item.TokenHash == currentTokenHash
                && item.RevokedAt is null
                && item.ExpiresAt > now);
            if (current is null)
            {
                return Task.FromResult(false);
            }

            current.RevokedAt = now;
            Tokens.Add(replacement);
            return Task.FromResult(true);
        }

        public Task RevokeAllRefreshTokensAsync(
            Guid userId,
            DateTimeOffset revokedAt,
            CancellationToken cancellationToken)
        {
            foreach (var token in Tokens.Where(item =>
                item.UserId == userId && item.RevokedAt is null))
            {
                token.RevokedAt = revokedAt;
            }

            return Task.CompletedTask;
        }
    }

    private sealed class FakePasswordService : IPasswordService
    {
        public string Hash(User user, string password) => $"hashed:{password}";

        public bool Verify(User user, string password) =>
            user.PasswordHash == Hash(user, password);
    }

    private sealed class FakeTokenService : ITokenService
    {
        private int _nextAccessToken;
        private int _nextRefreshToken;

        public AccessToken CreateAccessToken(User user, DateTimeOffset issuedAt) =>
            new($"access-{++_nextAccessToken}", issuedAt.AddMinutes(5));

        public RefreshTokenSecret CreateRefreshToken(DateTimeOffset issuedAt)
        {
            var value = $"refresh-{++_nextRefreshToken}";
            return new RefreshTokenSecret(value, HashRefreshToken(value), issuedAt.AddDays(7));
        }

        public string HashRefreshToken(string refreshToken) => $"hash:{refreshToken}";
    }
}
