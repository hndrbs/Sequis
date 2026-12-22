namespace Sequis.Infrastructure.Services;

public sealed record JwtOptions
{
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string SigningKey { get; init; } = string.Empty;
    public int AccessTokenMinutes { get; init; } = JwtTokenService.DefaultAccessTokenMinutes;
    public int RefreshTokenDays { get; init; } = JwtTokenService.DefaultRefreshTokenDays;
}
