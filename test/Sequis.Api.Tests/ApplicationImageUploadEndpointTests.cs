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

public sealed class ApplicationImageUploadEndpointTests
{
    private const string Issuer = "issuer";
    private const string Audience = "audience";
    private const string SigningKey = "01234567890123456789012345678901";

    [Fact]
    public async Task Upload_valid_jpg_image_returns_201_with_image_details()
    {
        var applicationId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var image = new ApplicationImageDto(
            Guid.NewGuid(),
            applicationId,
            "photo.jpg",
            "image/jpeg",
            6,
            new DateTimeOffset(2026, 12, 22, 8, 0, 0, TimeSpan.Zero));
        var service = new StubApplicationImageService(image);
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, userId);
        byte[] content = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];

        using var form = CreateMultipartContent(content, "photo.jpg", "image/jpeg");
        var response = await client.PostAsync(
            $"/api/applications/{applicationId}/images",
            form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = body.RootElement.GetProperty("data");
        Assert.Equal(image.Id.ToString(), data.GetProperty("id").GetString());
        Assert.Equal(applicationId.ToString(), data.GetProperty("applicationId").GetString());
        Assert.Equal("photo.jpg", data.GetProperty("fileName").GetString());
        Assert.Equal("image/jpeg", data.GetProperty("contentType").GetString());
        Assert.Equal(6, data.GetProperty("fileSize").GetInt64());
        var createdAt = DateTimeOffset.Parse(
            data.GetProperty("createdAt").GetString()!,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.RoundtripKind);
        Assert.Equal(TimeSpan.Zero, createdAt.Offset);

        Assert.Equal(applicationId, service.RequestedApplicationId);
        Assert.Equal(userId, service.UploadedBy);
        Assert.NotNull(service.UploadRequest);
        Assert.Equal("photo.jpg", service.UploadRequest!.FileName);
        Assert.Equal(content, service.UploadRequest.Content);
    }

    [Fact]
    public async Task Upload_valid_png_image_returns_201()
    {
        var applicationId = Guid.NewGuid();
        var image = new ApplicationImageDto(
            Guid.NewGuid(),
            applicationId,
            "photo.png",
            "image/png",
            8,
            DateTimeOffset.UtcNow);
        var service = new StubApplicationImageService(image);
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());
        byte[] content = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        using var form = CreateMultipartContent(content, "photo.png", "image/png");
        var response = await client.PostAsync(
            $"/api/applications/{applicationId}/images",
            form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(content, service.UploadRequest!.Content);
    }

    [Fact]
    public async Task Upload_unsupported_file_returns_400()
    {
        var service = new StubApplicationImageService(new UnsupportedImageFormatException());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());
        byte[] content = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        using var form = CreateMultipartContent(content, "document.pdf", "application/pdf");
        var response = await client.PostAsync(
            $"/api/applications/{Guid.NewGuid()}/images",
            form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("file", out _));
        Assert.Equal(1, service.UploadCallCount);
    }

    [Fact]
    public async Task Upload_oversized_image_returns_413()
    {
        var service = new StubApplicationImageService(new ImageTooLargeException());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());
        byte[] content = [0xFF, 0xD8, 0xFF, 0xE0];

        using var form = CreateMultipartContent(content, "large.jpg", "image/jpeg");
        var response = await client.PostAsync(
            $"/api/applications/{Guid.NewGuid()}/images",
            form);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(413, body.RootElement.GetProperty("status").GetInt32());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("file", out _));
        Assert.Equal(1, service.UploadCallCount);
    }

    [Fact]
    public async Task Upload_image_to_nonexistent_application_returns_404()
    {
        var service = new StubApplicationImageService(new ApplicationNotFoundException());
        await using var factory = CreateFactory(service);
        using var client = CreateAuthenticatedClient(factory, Guid.NewGuid());
        byte[] content = [0xFF, 0xD8, 0xFF, 0xE0];

        using var form = CreateMultipartContent(content, "photo.jpg", "image/jpeg");
        var response = await client.PostAsync(
            $"/api/applications/{Guid.NewGuid()}/images",
            form);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(404, body.RootElement.GetProperty("status").GetInt32());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("id", out _));
        Assert.Equal(1, service.UploadCallCount);
    }

    private static MultipartFormDataContent CreateMultipartContent(
        byte[] content,
        string fileName,
        string contentType)
    {
        var fileContent = new ByteArrayContent(content);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        var form = new MultipartFormDataContent();
        form.Add(fileContent, "file", fileName);
        return form;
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
        private readonly ApplicationImageDto? _image;
        private readonly Exception? _exception;

        public StubApplicationImageService(ApplicationImageDto image) => _image = image;

        public StubApplicationImageService(Exception exception) => _exception = exception;

        public Guid RequestedApplicationId { get; private set; }
        public Guid UploadedBy { get; private set; }
        public UploadApplicationImageRequest? UploadRequest { get; private set; }
        public int UploadCallCount { get; private set; }

        public Task<ApplicationImageDto> UploadImageAsync(
            Guid applicationId,
            UploadApplicationImageRequest request,
            Guid uploadedBy,
            CancellationToken cancellationToken)
        {
            RequestedApplicationId = applicationId;
            UploadRequest = request;
            UploadedBy = uploadedBy;
            UploadCallCount++;
            return _exception is null
                ? Task.FromResult(_image!)
                : Task.FromException<ApplicationImageDto>(_exception);
        }

        public Task<IReadOnlyList<ApplicationImageDto>> GetImagesAsync(
            Guid applicationId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ApplicationImageContentDto> GetImageAsync(
            Guid imageId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task DeleteImageAsync(
            Guid imageId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
