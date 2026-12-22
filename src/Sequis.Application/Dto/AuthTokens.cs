namespace Sequis.Application.Dto;

public sealed record AuthTokens(
    Guid UserId,
    string UserName,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

public sealed record RefreshTokenSecret(string Value, string Hash, DateTimeOffset ExpiresAt);
