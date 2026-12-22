using Sequis.Application.Dto;

namespace Sequis.Application.Interfaces;

public interface IAuthService
{
    Task<RegisteredUser> RegisterAsync(
        string userName,
        string password,
        CancellationToken cancellationToken);

    Task<AuthTokens> LoginAsync(
        string userName,
        string password,
        CancellationToken cancellationToken);

    Task<AuthTokens> RefreshAsync(string refreshToken, CancellationToken cancellationToken);

    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
}
