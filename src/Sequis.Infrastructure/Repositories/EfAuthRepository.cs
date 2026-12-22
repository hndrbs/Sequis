using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sequis.Application.Interfaces;
using Sequis.Application.Exceptions;
using Sequis.Domain;
using Sequis.Infrastructure.Persistence;

namespace Sequis.Infrastructure.Repositories;

public sealed class EfAuthRepository(SequisDbContext context) : IAuthRepository
{
    public Task<bool> UserNameExistsAsync(
        string userName,
        CancellationToken cancellationToken)
    {
        var loweredUserName = userName.ToLowerInvariant();
        return context.Users.AnyAsync(
            user => user.UserName.ToLower() == loweredUserName,
            cancellationToken);
    }

    public Task<User?> FindUserAsync(
        string userName,
        CancellationToken cancellationToken)
    {
        var loweredUserName = userName.ToLowerInvariant();
        return context.Users.AsNoTracking()
            .SingleOrDefaultAsync(
                user => user.UserName.ToLower() == loweredUserName,
                cancellationToken);
    }

    public async Task AddUserAsync(User user, CancellationToken cancellationToken)
    {
        context.Users.Add(user);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            throw new DuplicateUserNameException();
        }
    }

    public async Task AddRefreshTokenAsync(
        RefreshToken refreshToken,
        CancellationToken cancellationToken)
    {
        context.RefreshTokens.Add(refreshToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task<RefreshToken?> FindRefreshTokenAsync(
        string tokenHash,
        CancellationToken cancellationToken) =>
        context.RefreshTokens.AsNoTracking()
            .Include(token => token.User)
            .SingleOrDefaultAsync(
                token => token.TokenHash == tokenHash,
                cancellationToken);

    public async Task<bool> RevokeRefreshTokenAsync(
        string tokenHash,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken)
    {
        var revokedCount = await context.RefreshTokens
            .Where(token => token.TokenHash == tokenHash && token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAt, revokedAt),
                cancellationToken);

        return revokedCount > 0;
    }

    public async Task<bool> RotateRefreshTokenAsync(
        string currentTokenHash,
        DateTimeOffset now,
        RefreshToken replacement,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var revokedCount = await context.RefreshTokens
            .Where(token =>
                token.TokenHash == currentTokenHash
                && token.RevokedAt == null
                && token.ExpiresAt > now)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAt, now),
                cancellationToken);

        if (revokedCount == 0)
        {
            return false;
        }

        context.RefreshTokens.Add(replacement);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task RevokeAllRefreshTokensAsync(
        Guid userId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken)
    {
        await context.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAt, revokedAt),
                cancellationToken);
    }
}
