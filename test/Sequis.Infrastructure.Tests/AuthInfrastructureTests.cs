using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Sequis.Domain;
using Sequis.Infrastructure.Services;

namespace Sequis.Infrastructure.Tests;

public sealed class AuthInfrastructureTests
{

    private const string Issuer = "issuer";
    private const string Audience = "audience";
    private const string SigningKey = "01234567890123456789012345678901";
    
    [Fact]
    public void Password_service_hashes_and_verifies_passwords()
    {
        var user = CreateUser();
        var passwords = new AspNetPasswordService();

        user.PasswordHash = passwords.Hash(user, "a-strong-password");

        Assert.NotEqual("a-strong-password", user.PasswordHash);
        Assert.True(passwords.Verify(user, "a-strong-password"));
        Assert.False(passwords.Verify(user, "wrong-password"));
    }

    [Fact]
    public void Access_token_is_signed_for_five_minutes()
    {
        var user = CreateUser();
        var issuedAt = DateTimeOffset.UtcNow.AddSeconds(-1);
        var issued = new JwtTokenService(Issuer, Audience, SigningKey)
            .CreateAccessToken(user, issuedAt);
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(
            issued.Value,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = Issuer,
                ValidateAudience = true,
                ValidAudience = Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            },
            out var validatedToken);

        Assert.Equal(user.Id.ToString(), principal.FindFirstValue(JwtRegisteredClaimNames.Sub));
        Assert.Equal(user.UserName, principal.FindFirstValue(JwtRegisteredClaimNames.UniqueName));
        Assert.Equal(
            issuedAt.AddMinutes(5).ToUnixTimeSeconds(),
            issued.ExpiresAt.ToUnixTimeSeconds());
        Assert.Equal(
            issued.ExpiresAt.ToUnixTimeSeconds(),
            new DateTimeOffset(validatedToken.ValidTo, TimeSpan.Zero).ToUnixTimeSeconds());
    }

    [Fact]
    public void Refresh_token_is_random_and_only_its_hash_is_stored()
    {
        var service = new JwtTokenService(Issuer, Audience, SigningKey);
        var issuedAt = DateTimeOffset.UtcNow;
        var first = service.CreateRefreshToken(issuedAt);
        var second = service.CreateRefreshToken(issuedAt);

        Assert.NotEqual(first.Value, second.Value);
        Assert.NotEqual(first.Value, first.Hash);
        Assert.Equal(64, first.Hash.Length);
        Assert.Equal(first.Hash, service.HashRefreshToken(first.Value));
        Assert.Equal(issuedAt.AddDays(7), first.ExpiresAt);
    }

    [Fact]
    public void Jwt_token_service_rejects_a_short_signing_key()
    {
        Assert.Throws<InvalidOperationException>(() =>
            new JwtTokenService(Issuer, Audience, "too-short"));
    }

    private static User CreateUser() =>
        new()
        {
            Id = Guid.NewGuid(),
            UserName = "alice",
            PasswordHash = string.Empty,
            CreatedAt = DateTimeOffset.UtcNow
        };

}
