using System;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sequis.Application.Exceptions;
using Sequis.Application.Interfaces;

namespace Sequis.Api.Tests;

public sealed class AuthLoginEndpointTests
{
    [Fact]
    public async Task Login_valid_credentials_returns_200_with_tokens_and_expiry()
    {
        var userId = Guid.NewGuid();
        var accessExpiry = DateTimeOffset.UtcNow.AddMinutes(5);
        var refreshExpiry = DateTimeOffset.UtcNow.AddDays(7);
        await using var factory = CreateFactory(services =>
        {
            services.RemoveAll<IAuthService>();
            services.AddScoped<IAuthService>(_ => new StubAuthService(
                new AuthTokens(
                    userId,
                    "alice",
                    "access-token",
                    accessExpiry,
                    "refresh-token",
                    refreshExpiry)));
        });
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { userName = "alice", password = "StrongPass1" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        var data = document.RootElement.GetProperty("data");
        Assert.Equal("access-token", data.GetProperty("accessToken").GetString());
        Assert.Equal("refresh-token", data.GetProperty("refreshToken").GetString());
        var accessExpiresAt = DateTimeOffset.Parse(
            data.GetProperty("accessTokenExpiresAt").GetString()!,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);
        var refreshExpiresAt = DateTimeOffset.Parse(
            data.GetProperty("refreshTokenExpiresAt").GetString()!,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);
        Assert.Equal(accessExpiry.ToUnixTimeSeconds(), accessExpiresAt.ToUnixTimeSeconds());
        Assert.Equal(refreshExpiry.ToUnixTimeSeconds(), refreshExpiresAt.ToUnixTimeSeconds());
        Assert.Equal(TimeSpan.Zero, accessExpiresAt.Offset);
        Assert.Equal(TimeSpan.Zero, refreshExpiresAt.Offset);
        Assert.False(data.TryGetProperty("password", out _));
    }

    [Fact]
    public async Task Login_with_invalid_credentials_returns_401_without_tokens()
    {
        await using var factory = CreateFactory(services =>
        {
            services.RemoveAll<IAuthService>();
            services.AddScoped<IAuthService>(_ => new StubAuthService(
                new InvalidCredentialsException()));
        });
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { userName = "alice", password = "wrong-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        Assert.Equal(401, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(
            "The user name or password is incorrect.",
            document.RootElement.GetProperty("detail").GetString());
        Assert.True(
            document.RootElement.GetProperty("errors").TryGetProperty("credentials", out _));
        Assert.DoesNotContain("token", body, StringComparison.OrdinalIgnoreCase);
        Assert.False(document.RootElement.TryGetProperty("data", out _));
    }

    [Fact]
    public async Task Login_missing_credentials_returns_400_with_validation_errors()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("userName", out _));
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("password", out _));
    }

    private static WebApplicationFactory<Program> CreateFactory(
        Action<IServiceCollection>? configureServices = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                        "Host=127.0.0.1;Port=5432;Database=sequis;Username=test;Password=test",
                    ["Jwt:Issuer"] = "issuer",
                    ["Jwt:Audience"] = "audience",
                    ["Jwt:SigningKey"] = "01234567890123456789012345678901"
                });
            });
            if (configureServices is not null)
            {
                builder.ConfigureServices(configureServices);
            }
        });

    private sealed class StubAuthService : IAuthService
    {
        private readonly AuthTokens? _tokens;
        private readonly Exception? _exception;

        public StubAuthService(AuthTokens tokens) => _tokens = tokens;

        public StubAuthService(Exception exception) => _exception = exception;

        public Task<RegisteredUser> RegisterAsync(
            string userName,
            string password,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<AuthTokens> LoginAsync(
            string userName,
            string password,
            CancellationToken cancellationToken) =>
            _exception is null
                ? Task.FromResult(_tokens!)
                : Task.FromException<AuthTokens>(_exception);

        public Task<AuthTokens> RefreshAsync(
            string refreshToken,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task LogoutAsync(string refreshToken, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
