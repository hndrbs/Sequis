using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sequis.Application.Interfaces;

namespace Sequis.Api.Tests;

public sealed class AuthRegistrationEndpointTests
{
    [Fact]
    public async Task Register_valid_request_returns_201_with_user_and_no_secrets()
    {
        var userId = Guid.NewGuid();
        await using var factory = CreateFactory(services =>
        {
            services.RemoveAll<IAuthService>();
            services.AddScoped<IAuthService>(_ => new StubAuthService(
                new RegisteredUser(userId, "alice")));
        });
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { userName = "alice", password = "StrongPass1" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        var data = document.RootElement.GetProperty("data");
        Assert.Equal(userId.ToString(), data.GetProperty("id").GetString());
        Assert.Equal("alice", data.GetProperty("userName").GetString());
        Assert.Equal(
            ["id", "userName"],
            data.EnumerateObject().Select(property => property.Name).ToArray());
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("token", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Register_missing_fields_returns_400_with_validation_errors()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(400, body.RootElement.GetProperty("status").GetInt32());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("userName", out _));
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("password", out _));
    }

    [Theory]
    [InlineData("ab", "StrongPass1")]
    [InlineData("alice!", "StrongPass1")]
    [InlineData("alice", "short1")]
    [InlineData("alice", "12345678")]
    public async Task Register_invalid_fields_returns_400(string userName, string password)
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { userName, password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.NotEmpty(body.RootElement.GetProperty("errors").EnumerateObject());
    }

    [Fact]
    public async Task Register_returns_429_after_rate_limit()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        HttpResponseMessage? rejected = null;

        for (var attempt = 0; attempt < 11; attempt++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/auth/register",
                new { userName = "ab", password = "short" });
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                rejected = response;
                break;
            }

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        Assert.NotNull(rejected);
        using var body = JsonDocument.Parse(await rejected!.Content.ReadAsStringAsync());
        Assert.Equal(429, body.RootElement.GetProperty("status").GetInt32());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("rateLimit", out _));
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

    private sealed class StubAuthService(RegisteredUser registeredUser) : IAuthService
    {
        public Task<RegisteredUser> RegisterAsync(
            string userName,
            string password,
            CancellationToken cancellationToken) => Task.FromResult(registeredUser);

        public Task<AuthTokens> LoginAsync(
            string userName,
            string password,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<AuthTokens> RefreshAsync(
            string refreshToken,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task LogoutAsync(string refreshToken, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
