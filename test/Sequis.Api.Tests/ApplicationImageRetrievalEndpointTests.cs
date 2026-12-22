using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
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

public sealed class ApplicationImageRetrievalEndpointTests
{
    private const string Issuer = "issuer";
    private const string Audience = "audience";
    private const string SigningKey = "01234567890123456789012345678901";

    [Fact]
    public async Task Get_application_images_returns_200_with_metadata()
    {
        var applicationId = Guid.NewGuid();
        var images = new List<ApplicationImageDto>
        {
            new(
                Guid.NewGuid(),
                applicationId,
                "first.png",
                "image/png",
                10,
                new DateTimeOffset(2026, 12, 22, 7, 0, 0, TimeSpan.Zero)),
            new(
                Guid.NewGuid(),
                applicationId,
                "second.jpg",
                "image/jpeg",
                20,
                new DateTimeOffset(2026, 12, 22, 8, 0, 0, TimeSpan.Zero))
        };
        var service = new StubApplicationImageService(images);
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.GetAsync($"/api/applications/{applicationId}/images");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = body.RootElement.GetProperty("data");
        var items = data.EnumerateArray().ToArray();
        Assert.Equal(2, items.Length);
        Assert.Equal("first.png", items[0].GetProperty("fileName").GetString());
        Assert.Equal("image/png", items[0].GetProperty("contentType").GetString());
        Assert.Equal(10, items[0].GetProperty("fileSize").GetInt64());
        Assert.Equal(applicationId.ToString(), items[0].GetProperty("applicationId").GetString());
        var createdAt = DateTimeOffset.Parse(
            items[0].GetProperty("createdAt").GetString()!,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.RoundtripKind);
        Assert.Equal(TimeSpan.Zero, createdAt.Offset);
        Assert.Equal(applicationId, service.RequestedApplicationId);
    }

    [Fact]
    public async Task Get_image_content_returns_200_with_original_bytes()
    {
        var applicationId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        byte[] content = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01];
        var service = new StubApplicationImageService(
            new ApplicationImageContentDto(
                imageId,
                applicationId,
                "photo.png",
                "image/png",
                content));
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.GetAsync($"/api/images/{imageId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(content, await response.Content.ReadAsByteArrayAsync());
        Assert.Equal(imageId, service.RequestedImageId);
    }

    [Fact]
    public async Task Get_nonexistent_image_returns_404()
    {
        var service = new StubApplicationImageService(new ApplicationImageNotFoundException());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.GetAsync($"/api/images/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(404, body.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(
            "Application image was not found.",
            body.RootElement.GetProperty("detail").GetString());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("imageId", out _));
    }

    [Fact]
    public async Task Get_image_with_non_guid_id_returns_404()
    {
        var service = new StubApplicationImageService(new List<ApplicationImageDto>());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.GetAsync("/api/images/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_existing_image_returns_204()
    {
        var imageId = Guid.NewGuid();
        var service = new StubApplicationImageService(new List<ApplicationImageDto>());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.DeleteAsync($"/api/images/{imageId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(imageId, service.RequestedImageId);
        Assert.Equal(1, service.DeleteCallCount);
    }

    [Fact]
    public async Task Delete_nonexistent_image_returns_404()
    {
        var service = new StubApplicationImageService(new ApplicationImageNotFoundException());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());

        var response = await client.DeleteAsync($"/api/images/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(404, body.RootElement.GetProperty("status").GetInt32());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("imageId", out _));
        Assert.Equal(1, service.DeleteCallCount);
    }

    private static WebApplicationFactory<Program> CreateFactory(IApplicationImageService service) =>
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
                services.RemoveAll<IApplicationImageService>();
                services.AddScoped<IApplicationImageService>(_ => service);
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

    private sealed class StubApplicationImageService : IApplicationImageService
    {
        private readonly IReadOnlyList<ApplicationImageDto>? _images;
        private readonly ApplicationImageContentDto? _imageContent;
        private readonly Exception? _exception;

        public StubApplicationImageService(IReadOnlyList<ApplicationImageDto> images) =>
            _images = images;

        public StubApplicationImageService(ApplicationImageContentDto imageContent) =>
            _imageContent = imageContent;

        public StubApplicationImageService(Exception exception) => _exception = exception;

        public Guid RequestedApplicationId { get; private set; }
        public Guid RequestedImageId { get; private set; }
        public int DeleteCallCount { get; private set; }

        public Task<ApplicationImageDto> UploadImageAsync(
            Guid applicationId,
            UploadApplicationImageRequest request,
            Guid uploadedBy,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<ApplicationImageDto>> GetImagesAsync(
            Guid applicationId,
            CancellationToken cancellationToken)
        {
            RequestedApplicationId = applicationId;
            return _exception is null
                ? Task.FromResult(_images!)
                : Task.FromException<IReadOnlyList<ApplicationImageDto>>(_exception);
        }

        public Task<ApplicationImageContentDto> GetImageAsync(
            Guid imageId,
            CancellationToken cancellationToken)
        {
            RequestedImageId = imageId;
            return _exception is null
                ? Task.FromResult(_imageContent!)
                : Task.FromException<ApplicationImageContentDto>(_exception);
        }

        public Task DeleteImageAsync(
            Guid imageId,
            CancellationToken cancellationToken)
        {
            RequestedImageId = imageId;
            DeleteCallCount++;
            return _exception is null
                ? Task.CompletedTask
                : Task.FromException(_exception);
        }
    }
}
