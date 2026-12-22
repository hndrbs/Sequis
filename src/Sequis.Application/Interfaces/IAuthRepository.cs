using Sequis.Domain;

namespace Sequis.Application.Interfaces;

public interface IAuthRepository
{
    Task<bool> UserNameExistsAsync(string userName, CancellationToken cancellationToken);
    Task<User?> FindUserAsync(string userName, CancellationToken cancellationToken);
    Task AddUserAsync(User user, CancellationToken cancellationToken);
    Task AddRefreshTokenAsync(RefreshToken refreshToken, CancellationToken cancellationToken);
    Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken);
    Task<bool> RevokeRefreshTokenAsync(
        string tokenHash,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken);
    Task<bool> RotateRefreshTokenAsync(
        string currentTokenHash,
        DateTimeOffset now,
        RefreshToken replacement,
        CancellationToken cancellationToken);
    Task RevokeAllRefreshTokensAsync(
        Guid userId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken);
}
