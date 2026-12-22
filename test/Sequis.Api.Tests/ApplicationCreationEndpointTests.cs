using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Sequis.Application.Exceptions;
using Sequis.Application.Interfaces;
using Sequis.Domain;
using Sequis.Infrastructure.Services;

namespace Sequis.Api.Tests;

public sealed class ApplicationCreationEndpointTests
{
    private const string Issuer = "issuer";
    private const string Audience = "audience";
    private const string SigningKey = "01234567890123456789012345678901";

    [Fact]
    public async Task Create_valid_application_returns_201_with_id_and_submitted_status()
    {
        var userId = Guid.NewGuid();
        var applicationId = Guid.NewGuid();
        var service = new StubApplicationService(
            new InsuranceApplicationDto(
                applicationId,
                "APP-2026-0001",
                "Alice Tan",
                "LIFE-01",
                1500.50m,
                "Submitted",
                new DateTimeOffset(2026, 12, 22, 6, 0, 0, TimeSpan.Zero)));
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, userId);

        var response = await client.PostAsJsonAsync(
            "/api/applications",
            new
            {
                applicationNumber = "APP-2026-0001",
                customerName = "Alice Tan",
                productCode = "LIFE-01",
                premium = 1500.50m
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = body.RootElement.GetProperty("data");
        Assert.Equal(applicationId.ToString(), data.GetProperty("id").GetString());
        Assert.Equal("APP-2026-0001", data.GetProperty("applicationNumber").GetString());
        Assert.Equal("Submitted", data.GetProperty("status").GetString());
        var createdAt = DateTimeOffset.Parse(
            data.GetProperty("createdAt").GetString()!,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);
        Assert.Equal(TimeSpan.Zero, createdAt.Offset);
        Assert.Equal(new DateTimeOffset(2026, 12, 22, 6, 0, 0, TimeSpan.Zero), createdAt);
        Assert.Equal(userId, service.CreatedBy);
        Assert.NotNull(service.Request);
    }

    [Fact]
    public async Task Create_application_with_missing_mandatory_fields_returns_400_validation_errors()
    {
        var service = new StubApplicationService(CreateApplication());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.PostAsJsonAsync("/api/applications", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(400, body.RootElement.GetProperty("status").GetInt32());
        Assert.True(
            body.RootElement.GetProperty("errors").TryGetProperty("applicationNumber", out _));
        Assert.True(
            body.RootElement.GetProperty("errors").TryGetProperty("customerName", out _));
        Assert.True(
            body.RootElement.GetProperty("errors").TryGetProperty("productCode", out _));
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("premium", out _));
        Assert.Null(service.Request);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public async Task Create_application_with_non_positive_premium_returns_400_and_is_not_saved(
        decimal premium)
    {
        var service = new StubApplicationService(CreateApplication());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.PostAsJsonAsync(
            "/api/applications",
            new
            {
                applicationNumber = "APP-2026-0001",
                customerName = "Alice Tan",
                productCode = "LIFE-01",
                premium
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("premium", out _));
        Assert.Null(service.Request);
    }

    [Fact]
    public async Task Create_application_with_duplicate_number_returns_409()
    {
        var service = new StubApplicationService(new DuplicateApplicationNumberException());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.PostAsJsonAsync(
            "/api/applications",
            new
            {
                applicationNumber = "APP-2026-0001",
                customerName = "Alice Tan",
                productCode = "LIFE-01",
                premium = 1500.50m
            });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(409, body.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(
            "An application with that application number already exists.",
            body.RootElement.GetProperty("detail").GetString());
        Assert.True(
            body.RootElement.GetProperty("errors").TryGetProperty("applicationNumber", out _));
    }

    [Fact]
    public async Task Create_application_requires_authentication()
    {
        var service = new StubApplicationService(CreateApplication());
        await using var factory = CreateFactory(service);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/applications",
            new
            {
                applicationNumber = "APP-2026-0001",
                customerName = "Alice Tan",
                productCode = "LIFE-01",
                premium = 1500.50m
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(401, body.RootElement.GetProperty("status").GetInt32());
        Assert.Null(service.Request);
    }

    private static WebApplicationFactory<Program> CreateFactory(IApplicationService service) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                        "Host=127.0.0.1;Port=5432;Database=sequis;Username=test;Password=test",
                    ["Jwt:Issuer"] = Issuer,
                    ["Jwt:Audience"] = Audience,
                    ["Jwt:SigningKey"] = SigningKey
                });
            });
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IApplicationService>();
                services.AddScoped<IApplicationService>(_ => service);
            });
        });

    private static HttpClient CreateAuthenticatedClient(
        WebApplicationFactory<Program> factory,
        Guid userId)
    {
        var client = factory.CreateClient();
        var options = factory.Services
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
        var validation = options.TokenValidationParameters;
        var key = Assert.IsType<SymmetricSecurityKey>(validation.IssuerSigningKey);
        var token = new JwtTokenService(
            validation.ValidIssuer!,
            validation.ValidAudience!,
            Encoding.UTF8.GetString(key.Key)).CreateAccessToken(
            new User
            {
                Id = userId,
                UserName = "alice",
                PasswordHash = "hash",
                CreatedAt = DateTimeOffset.UtcNow
            },
            DateTimeOffset.UtcNow);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token.Value);
        return client;
    }

    private static InsuranceApplicationDto CreateApplication() =>
        new(
            Guid.NewGuid(),
            "APP-2026-0001",
            "Alice Tan",
            "LIFE-01",
            1500.50m,
            "Submitted",
            DateTimeOffset.UtcNow);

    private sealed class StubApplicationService : IApplicationService
    {
        private readonly InsuranceApplicationDto? _application;
        private readonly Exception? _exception;

        public StubApplicationService(InsuranceApplicationDto application) =>
            _application = application;

        public StubApplicationService(Exception exception) => _exception = exception;

        public CreateInsuranceApplicationRequest? Request { get; private set; }
        public Guid CreatedBy { get; private set; }

        public Task<InsuranceApplicationDto> CreateAsync(
            CreateInsuranceApplicationRequest request,
            Guid createdBy,
            CancellationToken cancellationToken)
        {
            Request = request;
            CreatedBy = createdBy;
            return _exception is null
                ? Task.FromResult(_application!)
                : Task.FromException<InsuranceApplicationDto>(_exception);
        }

        public Task<PagedResult<InsuranceApplicationDto>> GetAllAsync(
            GetInsuranceApplicationsQuery query,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<InsuranceApplicationDto> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<InsuranceApplicationDto> UpdateAsync(
            Guid id,
            UpdateInsuranceApplicationRequest request,
            Guid updatedBy,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task DeleteAsync(
            Guid id,
            Guid deletedBy,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
