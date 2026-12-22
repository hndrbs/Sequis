using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.Tokens;
using Sequis.Application.Interfaces;
using Sequis.Application.Dto;
using Sequis.Domain;

namespace Sequis.Infrastructure.Services;

public sealed class JwtTokenService : ITokenService
{
    public const int DefaultAccessTokenMinutes = 5;
    public const int DefaultRefreshTokenDays = 7;

    private readonly string _issuer;
    private readonly string _audience;
    private readonly SigningCredentials _signingCredentials;
    private readonly TimeSpan _accessTokenLifetime;
    private readonly TimeSpan _refreshTokenLifetime;

    public JwtTokenService(JwtOptions options)
        : this(
            options.Issuer,
            options.Audience,
            options.SigningKey,
            TimeSpan.FromMinutes(options.AccessTokenMinutes),
            TimeSpan.FromDays(options.RefreshTokenDays))
    {
    }

    public JwtTokenService(
        string issuer,
        string audience,
        string signingKey,
        TimeSpan? accessTokenLifetime = null,
        TimeSpan? refreshTokenLifetime = null)
    {
        if (string.IsNullOrWhiteSpace(issuer)
            || string.IsNullOrWhiteSpace(audience)
            || Encoding.UTF8.GetByteCount(signingKey) < 32)
        {
            throw new InvalidOperationException("JWT settings are invalid.");
        }

        _accessTokenLifetime = accessTokenLifetime ?? TimeSpan.FromMinutes(DefaultAccessTokenMinutes);
        _refreshTokenLifetime = refreshTokenLifetime ?? TimeSpan.FromDays(DefaultRefreshTokenDays);
        if (_accessTokenLifetime <= TimeSpan.Zero || _refreshTokenLifetime <= TimeSpan.Zero)
        {
            throw new InvalidOperationException("JWT settings are invalid.");
        }

        _issuer = issuer;
        _audience = audience;
        _signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);
    }

    public AccessToken CreateAccessToken(User user, DateTimeOffset issuedAt)
    {
        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(
            issuedAt.Add(_accessTokenLifetime).ToUnixTimeSeconds());
        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ],
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: _signingCredentials);

        return new AccessToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    public RefreshTokenSecret CreateRefreshToken(DateTimeOffset issuedAt)
    {
        var value = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(64));
        return new RefreshTokenSecret(
            value,
            HashRefreshToken(value),
            issuedAt.ToUniversalTime().Add(_refreshTokenLifetime));
    }

    public string HashRefreshToken(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
}
