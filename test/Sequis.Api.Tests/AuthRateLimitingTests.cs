using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Sequis.Api.Tests;

public sealed class AuthRateLimitingTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public AuthRateLimitingTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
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
        }).CreateClient();
    }

    [Fact]
    public async Task Auth_endpoints_return_429_after_limit()
    {
        HttpResponseMessage? rejected = null;

        for (var attempt = 0; attempt < 11; attempt++)
        {
            var response = await _client.PostAsJsonAsync(
                "/api/auth/login",
                new { userName = string.Empty, password = string.Empty });
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                rejected = response;
                break;
            }

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        Assert.NotNull(rejected);
        Assert.Equal(
            "application/problem+json",
            rejected!.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await rejected.Content.ReadAsStringAsync());
        Assert.Equal(429, body.RootElement.GetProperty("status").GetInt32());
        Assert.True(
            body.RootElement.GetProperty("errors").TryGetProperty("rateLimit", out _));
    }
}
