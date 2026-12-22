using Sequis.Application.Interfaces;
using Sequis.Application.Exceptions;
using Sequis.Application.Dto;
using Sequis.Domain;

namespace Sequis.Application.Services;

public sealed class AuthService(
    IAuthRepository repository,
    IPasswordService passwords,
    ITokenService tokens,
    TimeProvider timeProvider) : IAuthService
{
    public async Task<RegisteredUser> RegisterAsync(
        string userName,
        string password,
        CancellationToken cancellationToken)
    {
        var trimmedUserName = userName.Trim();

        if (await repository.UserNameExistsAsync(trimmedUserName, cancellationToken))
        {
            throw new DuplicateUserNameException();
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            UserName = trimmedUserName,
            PasswordHash = string.Empty,
            CreatedAt = timeProvider.GetUtcNow()
        };
        user.PasswordHash = passwords.Hash(user, password);

        await repository.AddUserAsync(user, cancellationToken);
        return new RegisteredUser(user.Id, user.UserName);
    }

    public async Task<AuthTokens> LoginAsync(
        string userName,
        string password,
        CancellationToken cancellationToken)
    {
        var user = await repository.FindUserAsync(userName.Trim(), cancellationToken);

        if (user is null || user.IsDeleted || !passwords.Verify(user, password))
        {
            throw new InvalidCredentialsException();
        }

        return await CreateSessionAsync(user, timeProvider.GetUtcNow(), cancellationToken);
    }

    public async Task<AuthTokens> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new InvalidRefreshTokenException();
        }

        var now = timeProvider.GetUtcNow();
        var currentTokenHash = tokens.HashRefreshToken(refreshToken);
        var current = await repository.FindRefreshTokenAsync(currentTokenHash, cancellationToken);

        if (current is null)
        {
            throw new InvalidRefreshTokenException();
        }

        if (current.RevokedAt is not null)
        {
            await repository.RevokeAllRefreshTokensAsync(
                current.UserId,
                now,
                cancellationToken);
            throw new InvalidRefreshTokenException();
        }

        if (current.ExpiresAt <= now || current.User.IsDeleted)
        {
            throw new InvalidRefreshTokenException();
        }

        var next = tokens.CreateRefreshToken(now);
        var accessToken = tokens.CreateAccessToken(current.User, now);
        if (!await repository.RotateRefreshTokenAsync(
                currentTokenHash,
                now,
                ToEntity(current.UserId, next, now),
                cancellationToken))
        {
            await repository.RevokeAllRefreshTokensAsync(
                current.UserId,
                now,
                cancellationToken);
            throw new InvalidRefreshTokenException();
        }

        return new AuthTokens(
            current.User.Id,
            current.User.UserName,
            accessToken.Value,
            accessToken.ExpiresAt.ToUniversalTime(),
            next.Value,
            next.ExpiresAt.ToUniversalTime());
    }

    public async Task LogoutAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        await repository.RevokeRefreshTokenAsync(
            tokens.HashRefreshToken(refreshToken),
            timeProvider.GetUtcNow(),
            cancellationToken);
    }

    private async Task<AuthTokens> CreateSessionAsync(
        User user,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var refresh = tokens.CreateRefreshToken(now);
        var accessToken = tokens.CreateAccessToken(user, now);
        await repository.AddRefreshTokenAsync(
            ToEntity(user.Id, refresh, now),
            cancellationToken);

        return new AuthTokens(
            user.Id,
            user.UserName,
            accessToken.Value,
            accessToken.ExpiresAt.ToUniversalTime(),
            refresh.Value,
            refresh.ExpiresAt.ToUniversalTime());
    }

    private static RefreshToken ToEntity(
        Guid userId,
        RefreshTokenSecret secret,
        DateTimeOffset now) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = secret.Hash,
            CreatedAt = now,
            ExpiresAt = secret.ExpiresAt
        };
}
