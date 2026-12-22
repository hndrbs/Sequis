using Sequis.Application.Dto;
using Sequis.Application.Exceptions;
using Sequis.Application.Interfaces;
using Sequis.Application.Services;
using Sequis.Domain;

namespace Sequis.Application.Tests;

public sealed class ApplicationImageServiceTests
{
    [Fact]
    public async Task UploadImageAsync_stores_valid_jpg_image()
    {
        var fixture = new ImageFixture();
        var application = CreateStoredApplication();
        fixture.ApplicationRepository.Applications.Add(application);
        var uploadedBy = Guid.NewGuid();
        byte[] content = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46];

        var before = DateTimeOffset.UtcNow;
        var result = await fixture.Service.UploadImageAsync(
            application.Id,
            new UploadApplicationImageRequest
            {
                FileName = " photo.jpg ",
                Content = content
            },
            uploadedBy,
            CancellationToken.None);
        var after = DateTimeOffset.UtcNow;

        var image = Assert.Single(fixture.ImageRepository.Images);
        Assert.Equal("photo.jpg", image.FileName);
        Assert.Equal("image/jpeg", image.ContentType);
        Assert.Equal(content.LongLength, image.FileSize);
        Assert.Equal(content, image.Content);
        Assert.Equal(application.Id, image.ApplicationId);
        Assert.Equal(uploadedBy, image.CreatedBy);
        Assert.InRange(image.CreatedAt, before, after);
        Assert.Equal(image.Id, result.Id);
        Assert.Equal("photo.jpg", result.FileName);
        Assert.Equal("image/jpeg", result.ContentType);
        Assert.Equal(content.LongLength, result.FileSize);
    }

    [Fact]
    public async Task UploadImageAsync_stores_valid_png_image()
    {
        var fixture = new ImageFixture();
        var application = CreateStoredApplication();
        fixture.ApplicationRepository.Applications.Add(application);
        byte[] content = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];

        var result = await fixture.Service.UploadImageAsync(
            application.Id,
            new UploadApplicationImageRequest
            {
                FileName = "photo.png",
                Content = content
            },
            Guid.NewGuid(),
            CancellationToken.None);

        var image = Assert.Single(fixture.ImageRepository.Images);
        Assert.Equal("image/png", image.ContentType);
        Assert.Equal(content.LongLength, image.FileSize);
        Assert.Equal(content, image.Content);
        Assert.Equal("image/png", result.ContentType);
        Assert.Equal(content.LongLength, result.FileSize);
    }

    [Fact]
    public async Task UploadImageAsync_rejects_unsupported_content_regardless_of_extension()
    {
        var fixture = new ImageFixture();
        var application = CreateStoredApplication();
        fixture.ApplicationRepository.Applications.Add(application);
        byte[] pdfContent = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        await Assert.ThrowsAsync<UnsupportedImageFormatException>(() =>
            fixture.Service.UploadImageAsync(
                application.Id,
                new UploadApplicationImageRequest
                {
                    FileName = "document.jpg",
                    Content = pdfContent
                },
                Guid.NewGuid(),
                CancellationToken.None));

        Assert.Empty(fixture.ImageRepository.Images);
    }

    [Fact]
    public async Task UploadImageAsync_rejects_image_exceeding_maximum_size()
    {
        var fixture = new ImageFixture();
        var application = CreateStoredApplication();
        fixture.ApplicationRepository.Applications.Add(application);
        var content = new byte[ApplicationImageService.MaxImageSizeBytes + 1];
        content[0] = 0xFF;
        content[1] = 0xD8;
        content[2] = 0xFF;

        await Assert.ThrowsAsync<ImageTooLargeException>(() =>
            fixture.Service.UploadImageAsync(
                application.Id,
                new UploadApplicationImageRequest
                {
                    FileName = "large.jpg",
                    Content = content
                },
                Guid.NewGuid(),
                CancellationToken.None));

        Assert.Empty(fixture.ImageRepository.Images);
    }

    [Fact]
    public async Task UploadImageAsync_throws_when_application_does_not_exist()
    {
        var fixture = new ImageFixture();
        byte[] content = [0xFF, 0xD8, 0xFF, 0xE0];

        await Assert.ThrowsAsync<ApplicationNotFoundException>(() =>
            fixture.Service.UploadImageAsync(
                Guid.NewGuid(),
                new UploadApplicationImageRequest
                {
                    FileName = "photo.jpg",
                    Content = content
                },
                Guid.NewGuid(),
                CancellationToken.None));

        Assert.Empty(fixture.ImageRepository.Images);
    }

    [Fact]
    public async Task GetImagesAsync_returns_metadata_ordered_by_created_at()
    {
        var fixture = new ImageFixture();
        var application = CreateStoredApplication();
        fixture.ApplicationRepository.Applications.Add(application);
        var otherApplication = CreateStoredApplication();
        fixture.ApplicationRepository.Applications.Add(otherApplication);
        fixture.ImageRepository.Images.AddRange(
        [
            CreateStoredImage(
                application.Id,
                "second.png",
                "image/png",
                [0x89, 0x50, 0x4E, 0x47],
                ImageFixture.Now.AddMinutes(1)),
            CreateStoredImage(
                application.Id,
                "first.jpg",
                "image/jpeg",
                [0xFF, 0xD8, 0xFF],
                ImageFixture.Now),
            CreateStoredImage(
                otherApplication.Id,
                "other.jpg",
                "image/jpeg",
                [0xFF, 0xD8, 0xFF],
                ImageFixture.Now)
        ]);

        var result = await fixture.Service.GetImagesAsync(
            application.Id,
            CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Equal("first.jpg", result[0].FileName);
        Assert.Equal("second.png", result[1].FileName);
        Assert.Equal(application.Id, result[0].ApplicationId);
        Assert.Equal(TimeSpan.Zero, result[0].CreatedAt.Offset);
        Assert.Equal("image/jpeg", result[0].ContentType);
    }

    [Fact]
    public async Task GetImagesAsync_throws_when_application_does_not_exist()
    {
        var fixture = new ImageFixture();

        await Assert.ThrowsAsync<ApplicationNotFoundException>(() =>
            fixture.Service.GetImagesAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task GetImageAsync_returns_original_image_content()
    {
        var fixture = new ImageFixture();
        var application = CreateStoredApplication();
        fixture.ApplicationRepository.Applications.Add(application);
        byte[] content = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01];
        var stored = CreateStoredImage(
            application.Id,
            "photo.png",
            "image/png",
            content,
            ImageFixture.Now);
        fixture.ImageRepository.Images.Add(stored);

        var result = await fixture.Service.GetImageAsync(
            stored.Id,
            CancellationToken.None);

        Assert.Equal(stored.Id, result.Id);
        Assert.Equal(application.Id, result.ApplicationId);
        Assert.Equal("photo.png", result.FileName);
        Assert.Equal("image/png", result.ContentType);
        Assert.Equal(content, result.Content);
    }

    [Fact]
    public async Task GetImageAsync_throws_when_image_does_not_exist()
    {
        var fixture = new ImageFixture();

        await Assert.ThrowsAsync<ApplicationImageNotFoundException>(() =>
            fixture.Service.GetImageAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task DeleteImageAsync_removes_image()
    {
        var fixture = new ImageFixture();
        var application = CreateStoredApplication();
        fixture.ApplicationRepository.Applications.Add(application);
        var stored = CreateStoredImage(
            application.Id,
            "photo.jpg",
            "image/jpeg",
            [0xFF, 0xD8, 0xFF],
            ImageFixture.Now);
        fixture.ImageRepository.Images.Add(stored);

        await fixture.Service.DeleteImageAsync(stored.Id, CancellationToken.None);

        Assert.Empty(fixture.ImageRepository.Images);
        await Assert.ThrowsAsync<ApplicationImageNotFoundException>(() =>
            fixture.Service.GetImageAsync(stored.Id, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteImageAsync_throws_when_image_does_not_exist()
    {
        var fixture = new ImageFixture();

        await Assert.ThrowsAsync<ApplicationImageNotFoundException>(() =>
            fixture.Service.DeleteImageAsync(Guid.NewGuid(), CancellationToken.None));
    }

    private static ApplicationImage CreateStoredImage(
        Guid applicationId,
        string fileName,
        string contentType,
        byte[] content,
        DateTimeOffset createdAt) =>
        new()
        {
            Id = Guid.NewGuid(),
            FileName = fileName,
            ContentType = contentType,
            FileSize = content.LongLength,
            Content = content,
            ApplicationId = applicationId,
            CreatedBy = Guid.NewGuid(),
            CreatedAt = createdAt
        };

    private static InsuranceApplication CreateStoredApplication() =>
        new()
        {
            Id = Guid.NewGuid(),
            ApplicationNumber = "APP-2026-0001",
            CustomerName = "Alice Tan",
            ProductCode = "LIFE-01",
            Premium = 1000m,
            CreatedBy = Guid.NewGuid(),
            CreatedAt = ImageFixture.Now
        };

    private sealed class ImageFixture
    {
        public static readonly DateTimeOffset Now =
            new(2026, 12, 22, 3, 0, 0, TimeSpan.Zero);

        public InMemoryApplicationRepository ApplicationRepository { get; } = new();
        public InMemoryApplicationImageRepository ImageRepository { get; } = new();
        public ApplicationImageService Service { get; }

        public ImageFixture()
        {
            Service = new ApplicationImageService(ApplicationRepository, ImageRepository);
        }
    }

    private sealed class InMemoryApplicationRepository : IApplicationRepository
    {
        public List<InsuranceApplication> Applications { get; } = [];

        public Task<bool> ApplicationNumberExistsAsync(
            string applicationNumber,
            Guid? excludedApplicationId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<InsuranceApplication?> FindByIdAsync(
            Guid id,
            CancellationToken cancellationToken) =>
            Task.FromResult(Applications.SingleOrDefault(application =>
                application.Id == id && !application.IsDeleted));

        public Task AddApplicationAsync(
            InsuranceApplication application,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task UpdateAsync(
            InsuranceApplication application,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<(IReadOnlyList<InsuranceApplication> Items, int TotalCount)> GetPagedAsync(
            int page,
            int pageSize,
            ApplicationStatus? status,
            bool sortDescending,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ApplicationSummaryDto> GetSummaryAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class InMemoryApplicationImageRepository : IApplicationImageRepository
    {
        public List<ApplicationImage> Images { get; } = [];

        public Task AddAsync(
            ApplicationImage image,
            CancellationToken cancellationToken)
        {
            Images.Add(image);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<ApplicationImageDto>> GetByApplicationIdAsync(
            Guid applicationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ApplicationImageDto>>(
                Images
                    .Where(image => image.ApplicationId == applicationId)
                    .OrderBy(image => image.CreatedAt)
                    .ThenBy(image => image.Id)
                    .Select(image => new ApplicationImageDto(
                        image.Id,
                        image.ApplicationId,
                        image.FileName,
                        image.ContentType,
                        image.FileSize,
                        image.CreatedAt.ToUniversalTime()))
                    .ToArray());

        public Task<ApplicationImage?> FindByIdAsync(
            Guid imageId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Images.SingleOrDefault(image => image.Id == imageId));

        public Task<bool> DeleteAsync(
            Guid imageId,
            CancellationToken cancellationToken)
        {
            var image = Images.SingleOrDefault(item => item.Id == imageId);
            if (image is null)
            {
                return Task.FromResult(false);
            }

            Images.Remove(image);
            return Task.FromResult(true);
        }
    }
}
