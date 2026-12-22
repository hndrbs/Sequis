using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Sequis.Application.Exceptions;
using Sequis.Application.Interfaces;
using Sequis.Domain;
using Sequis.Infrastructure.Services;

namespace Sequis.Api.Tests;

public sealed class ApplicationByIdEndpointTests
{
    private const string Issuer = "issuer";
    private const string Audience = "audience";
    private const string SigningKey = "01234567890123456789012345678901";

    [Fact]
    public async Task Get_existing_application_returns_200_with_details()
    {
        var application = CreateApplication();
        var service = new StubApplicationService(application);
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.GetAsync($"/api/applications/{application.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = body.RootElement.GetProperty("data");
        Assert.Equal(application.Id.ToString(), data.GetProperty("id").GetString());
        Assert.Equal("APP-2026-0001", data.GetProperty("applicationNumber").GetString());
        Assert.Equal("Alice Tan", data.GetProperty("customerName").GetString());
        Assert.Equal("LIFE-01", data.GetProperty("productCode").GetString());
        Assert.Equal(1500.50m, data.GetProperty("premium").GetDecimal());
        Assert.Equal("Submitted", data.GetProperty("status").GetString());
        Assert.Equal(application.Id, service.RequestedId);
    }

    [Fact]
    public async Task Get_nonexistent_application_returns_404()
    {
        var service = new StubApplicationService(new ApplicationNotFoundException());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.GetAsync($"/api/applications/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(404, body.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Application was not found.", body.RootElement.GetProperty("detail").GetString());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("id", out _));
    }

    [Fact]
    public async Task Get_application_with_non_guid_id_returns_404()
    {
        var service = new StubApplicationService(CreateApplication());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.GetAsync("/api/applications/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_existing_application_returns_200_and_updates_data()
    {
        var application = CreateApplication();
        var service = new StubApplicationService(application);
        var userId = Guid.NewGuid();
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, userId);

        var response = await client.PutAsJsonAsync(
            $"/api/applications/{application.Id}",
            new
            {
                applicationNumber = "APP-2026-0099",
                customerName = "Bob Lim",
                productCode = "HEALTH-02",
                premium = 2500.75m,
                status = "Underwriting"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(
            application.Id.ToString(),
            body.RootElement.GetProperty("data").GetProperty("id").GetString());
        Assert.Equal(application.Id, service.RequestedId);
        Assert.Equal(userId, service.UpdatedBy);
        Assert.NotNull(service.UpdateRequest);
        Assert.Equal("APP-2026-0099", service.UpdateRequest!.ApplicationNumber);
        Assert.Equal("Bob Lim", service.UpdateRequest.CustomerName);
        Assert.Equal("HEALTH-02", service.UpdateRequest.ProductCode);
        Assert.Equal(2500.75m, service.UpdateRequest.Premium);
        Assert.Equal(ApplicationStatus.Underwriting, service.UpdateRequest.Status);
    }

    [Fact]
    public async Task Update_application_with_invalid_status_transition_returns_400()
    {
        var service = new StubApplicationService(
            new InvalidApplicationStatusTransitionException(
                ApplicationStatus.Submitted,
                ApplicationStatus.Approved));
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.PutAsJsonAsync(
            $"/api/applications/{Guid.NewGuid()}",
            new
            {
                applicationNumber = "APP-2026-0001",
                customerName = "Alice Tan",
                productCode = "LIFE-01",
                premium = 1500.50m,
                status = "Approved"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("status", out _));
        Assert.Equal(1, service.UpdateCallCount);
    }

    [Fact]
    public async Task Update_application_with_duplicate_number_returns_409()
    {
        var service = new StubApplicationService(new DuplicateApplicationNumberException());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.PutAsJsonAsync(
            $"/api/applications/{Guid.NewGuid()}",
            new
            {
                applicationNumber = "APP-2026-0001",
                customerName = "Alice Tan",
                productCode = "LIFE-01",
                premium = 1500.50m
            });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(
            body.RootElement.GetProperty("errors").TryGetProperty("applicationNumber", out _));
        Assert.Equal(1, service.UpdateCallCount);
    }

    [Fact]
    public async Task Update_nonexistent_application_returns_404()
    {
        var service = new StubApplicationService(new ApplicationNotFoundException());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.PutAsJsonAsync(
            $"/api/applications/{Guid.NewGuid()}",
            new
            {
                applicationNumber = "APP-2026-0001",
                customerName = "Alice Tan",
                productCode = "LIFE-01",
                premium = 1500.50m
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(1, service.UpdateCallCount);
    }

    [Fact]
    public async Task Update_application_with_invalid_data_returns_400_and_does_not_update()
    {
        var service = new StubApplicationService(CreateApplication());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.PutAsJsonAsync(
            $"/api/applications/{Guid.NewGuid()}",
            new
            {
                applicationNumber = "",
                customerName = "Alice Tan",
                productCode = "LIFE-01",
                premium = 0
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = body.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("applicationNumber", out _));
        Assert.True(errors.TryGetProperty("premium", out _));
        Assert.Equal(0, service.UpdateCallCount);
    }

    [Fact]
    public async Task Delete_existing_application_returns_204()
    {
        var application = CreateApplication();
        var service = new StubApplicationService(application);
        var userId = Guid.NewGuid();
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, userId);

        var response = await client.DeleteAsync($"/api/applications/{application.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(application.Id, service.RequestedId);
        Assert.Equal(userId, service.DeletedBy);
        Assert.Equal(1, service.DeleteCallCount);
    }

    [Fact]
    public async Task Delete_nonexistent_application_returns_404()
    {
        var service = new StubApplicationService(new ApplicationNotFoundException());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.DeleteAsync($"/api/applications/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(1, service.DeleteCallCount);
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
            new DateTimeOffset(2026, 12, 22, 6, 0, 0, TimeSpan.Zero));

    private sealed class StubApplicationService : IApplicationService
    {
        private readonly InsuranceApplicationDto? _application;
        private readonly Exception? _exception;

        public StubApplicationService(InsuranceApplicationDto application) =>
            _application = application;

        public StubApplicationService(Exception exception) => _exception = exception;

        public Guid RequestedId { get; private set; }
        public UpdateInsuranceApplicationRequest? UpdateRequest { get; private set; }
        public Guid UpdatedBy { get; private set; }
        public Guid DeletedBy { get; private set; }
        public int UpdateCallCount { get; private set; }
        public int DeleteCallCount { get; private set; }

        public Task<InsuranceApplicationDto> CreateAsync(
            CreateInsuranceApplicationRequest request,
            Guid createdBy,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<PagedResult<InsuranceApplicationDto>> GetAllAsync(
            GetInsuranceApplicationsQuery query,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ApplicationSummaryDto> GetSummaryAsync(
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<InsuranceApplicationDto> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
        {
            RequestedId = id;
            return _exception is null
                ? Task.FromResult(_application!)
                : Task.FromException<InsuranceApplicationDto>(_exception);
        }

        public Task<InsuranceApplicationDto> UpdateAsync(
            Guid id,
            UpdateInsuranceApplicationRequest request,
            Guid updatedBy,
            CancellationToken cancellationToken)
        {
            RequestedId = id;
            UpdateRequest = request;
            UpdatedBy = updatedBy;
            UpdateCallCount++;
            return _exception is null
                ? Task.FromResult(_application!)
                : Task.FromException<InsuranceApplicationDto>(_exception);
        }

        public Task DeleteAsync(
            Guid id,
            Guid deletedBy,
            CancellationToken cancellationToken)
        {
            RequestedId = id;
            DeletedBy = deletedBy;
            DeleteCallCount++;
            return _exception is null
                ? Task.CompletedTask
                : Task.FromException(_exception);
        }
    }
}
