using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Sequis.Application.Interfaces;
using Sequis.Domain;
using Sequis.Infrastructure.Services;

namespace Sequis.Api.Tests;

public sealed class ApplicationRetrievalEndpointTests
{
    private const string Issuer = "issuer";
    private const string Audience = "audience";
    private const string SigningKey = "01234567890123456789012345678901";

    [Fact]
    public async Task Get_applications_returns_200_with_paginated_data()
    {
        var application = CreateApplication();
        var pagination = new Pagination(2, 5, 12, 3, "Approved", "createdAt asc");
        var service = new StubApplicationService(
            new PagedResult<InsuranceApplicationDto>([application], pagination));
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.GetAsync(
            "/api/applications?page=2&pageSize=5&status=Approved&sort=CreatedAtAsc");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = body.RootElement.GetProperty("data");
        var item = Assert.Single(data.EnumerateArray());
        Assert.Equal(application.Id.ToString(), item.GetProperty("id").GetString());
        Assert.Equal("Submitted", item.GetProperty("status").GetString());
        var paginationBody = body.RootElement.GetProperty("pagination");
        Assert.Equal(2, paginationBody.GetProperty("page").GetInt32());
        Assert.Equal(5, paginationBody.GetProperty("pageSize").GetInt32());
        Assert.Equal(12, paginationBody.GetProperty("totalItems").GetInt32());
        Assert.Equal(3, paginationBody.GetProperty("totalPages").GetInt32());
        Assert.Equal("Approved", paginationBody.GetProperty("status").GetString());
        Assert.Equal("createdAt asc", paginationBody.GetProperty("sort").GetString());

        Assert.NotNull(service.Query);
        Assert.Equal(2, service.Query!.Page);
        Assert.Equal(5, service.Query.PageSize);
        Assert.Equal(ApplicationStatus.Approved, service.Query.Status);
        Assert.Equal(ApplicationSort.CreatedAtAsc, service.Query.Sort);
    }

    [Fact]
    public async Task Get_applications_when_empty_returns_200_with_empty_collection()
    {
        var service = new StubApplicationService(
            new PagedResult<InsuranceApplicationDto>(
                [],
                new Pagination(1, 10, 0, 0, null, "createdAt desc")));
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.GetAsync("/api/applications");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Empty(body.RootElement.GetProperty("data").EnumerateArray());
        var pagination = body.RootElement.GetProperty("pagination");
        Assert.Equal(1, pagination.GetProperty("page").GetInt32());
        Assert.Equal(10, pagination.GetProperty("pageSize").GetInt32());
        Assert.Equal(0, pagination.GetProperty("totalItems").GetInt32());
        Assert.Equal(0, pagination.GetProperty("totalPages").GetInt32());
        Assert.Equal("createdAt desc", pagination.GetProperty("sort").GetString());
        Assert.Equal(1, service.Query!.Page);
        Assert.Equal(ApplicationSort.CreatedAtDesc, service.Query.Sort);
    }

    [Fact]
    public async Task Get_application_summary_returns_status_counts()
    {
        var service = new StubApplicationService(
            new PagedResult<InsuranceApplicationDto>(
                [],
                new Pagination(1, 10, 0, 0, null, "createdAt desc")))
        {
            Summary = new ApplicationSummaryDto(12, 4, 6, 2)
        };
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.GetAsync("/api/applications/summary");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = body.RootElement.GetProperty("data");
        Assert.Equal(12, data.GetProperty("totalCount").GetInt32());
        Assert.Equal(4, data.GetProperty("approvedCount").GetInt32());
        Assert.Equal(6, data.GetProperty("submittedCount").GetInt32());
        Assert.Equal(2, data.GetProperty("rejectedCount").GetInt32());
    }

    [Fact]
    public async Task Get_applications_with_invalid_pagination_returns_400_validation_errors()
    {
        var service = new StubApplicationService(
            new PagedResult<InsuranceApplicationDto>(
                [],
                new Pagination(1, 10, 0, 0, null, "createdAt desc")));
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.GetAsync("/api/applications?page=0&pageSize=101");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = body.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("page", out _));
        Assert.True(errors.TryGetProperty("pageSize", out _));
        Assert.Null(service.Query);
    }

    [Fact]
    public async Task Get_applications_with_invalid_sort_returns_400_validation_errors()
    {
        var service = new StubApplicationService(
            new PagedResult<InsuranceApplicationDto>(
                [],
                new Pagination(1, 10, 0, 0, null, "createdAt desc")));
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.GetAsync("/api/applications?sort=Unknown");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("sort", out _));
        Assert.Null(service.Query);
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

    private sealed class StubApplicationService(PagedResult<InsuranceApplicationDto> result)
        : IApplicationService
    {
        public GetInsuranceApplicationsQuery? Query { get; private set; }
        public ApplicationSummaryDto? Summary { get; init; }

        public Task<InsuranceApplicationDto> CreateAsync(
            CreateInsuranceApplicationRequest request,
            Guid createdBy,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<PagedResult<InsuranceApplicationDto>> GetAllAsync(
            GetInsuranceApplicationsQuery query,
            CancellationToken cancellationToken)
        {
            Query = query;
            return Task.FromResult(result);
        }

        public Task<ApplicationSummaryDto> GetSummaryAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult(Summary ?? throw new NotSupportedException());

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
