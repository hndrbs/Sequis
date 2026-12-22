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
    public void Password_service_salts_each_hash_and_never_stores_plain_text()
    {
        var user = CreateUser();
        var passwords = new AspNetPasswordService();

        var first = passwords.Hash(user, "a-strong-password");
        var second = passwords.Hash(user, "a-strong-password");

        Assert.NotEqual("a-strong-password", first);
        Assert.NotEqual(first, second);
        Assert.DoesNotContain("a-strong-password", first);
        user.PasswordHash = first;
        Assert.True(passwords.Verify(user, "a-strong-password"));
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
            CreateValidationParameters(),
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

    [Theory]
    [InlineData("other-issuer", Audience)]
    [InlineData(Issuer, "other-audience")]
    public void Access_token_is_rejected_with_wrong_issuer_or_audience(
        string issuer,
        string audience)
    {
        var token = new JwtTokenService(Issuer, Audience, SigningKey)
            .CreateAccessToken(CreateUser(), DateTimeOffset.UtcNow);
        var parameters = CreateValidationParameters();
        parameters.ValidIssuer = issuer;
        parameters.ValidAudience = audience;
        var handler = new JwtSecurityTokenHandler();

        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(token.Value, parameters, out _));
    }

    [Fact]
    public void Access_token_is_rejected_when_expired()
    {
        var token = new JwtTokenService(Issuer, Audience, SigningKey)
            .CreateAccessToken(CreateUser(), DateTimeOffset.UtcNow.AddMinutes(-10));
        var handler = new JwtSecurityTokenHandler();

        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(token.Value, CreateValidationParameters(), out _));
    }

    [Fact]
    public void Access_token_is_rejected_when_signature_is_tampered()
    {
        var token = new JwtTokenService(Issuer, Audience, SigningKey)
            .CreateAccessToken(CreateUser(), DateTimeOffset.UtcNow);
        var parts = token.Value.Split('.');
        var signature = parts[2];
        parts[2] = (signature[0] == 'A' ? "B" : "A") + signature[1..];
        var handler = new JwtSecurityTokenHandler();

        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(string.Join('.', parts), CreateValidationParameters(), out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("too-short")]
    public void Jwt_token_service_rejects_missing_or_short_signing_keys(string signingKey)
    {
        Assert.Throws<InvalidOperationException>(() =>
            new JwtTokenService(Issuer, Audience, signingKey));
    }

    private static TokenValidationParameters CreateValidationParameters() =>
        new()
        {
            ValidateIssuer = true,
            ValidIssuer = Issuer,
            ValidateAudience = true,
            ValidAudience = Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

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

    [Fact]
    public void Token_service_uses_configured_lifetimes()
    {
        var issuedAt = DateTimeOffset.UtcNow;
        var service = new JwtTokenService(
            Issuer,
            Audience,
            SigningKey,
            TimeSpan.FromMinutes(15),
            TimeSpan.FromHours(2));

        var accessToken = service.CreateAccessToken(CreateUser(), issuedAt);
        var refreshToken = service.CreateRefreshToken(issuedAt);

        Assert.Equal(
            issuedAt.AddMinutes(15).ToUnixTimeSeconds(),
            accessToken.ExpiresAt.ToUnixTimeSeconds());
        Assert.Equal(issuedAt.AddHours(2), refreshToken.ExpiresAt);
    }

    [Theory]
    [InlineData(0, 7)]
    [InlineData(-1, 7)]
    [InlineData(5, 0)]
    [InlineData(5, -1)]
    public void Jwt_token_service_rejects_non_positive_lifetimes(
        int accessTokenMinutes,
        int refreshTokenDays)
    {
        Assert.Throws<InvalidOperationException>(() =>
            new JwtTokenService(
                Issuer,
                Audience,
                SigningKey,
                TimeSpan.FromMinutes(accessTokenMinutes),
                TimeSpan.FromDays(refreshTokenDays)));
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
