using Sequis.Application.Dto;
using Sequis.Application.Exceptions;
using Sequis.Application.Interfaces;
using Sequis.Domain;

namespace Sequis.Application.Services;

public sealed class ApplicationImageService(
    IApplicationRepository applicationRepository,
    IApplicationImageRepository imageRepository,
    TimeProvider timeProvider,
    long maxImageSizeBytes = ApplicationImageService.DefaultMaxImageSizeBytes) : IApplicationImageService
{
    public const long DefaultMaxImageSizeBytes = 5 * 1024 * 1024;
    private readonly long _maxImageSizeBytes = maxImageSizeBytes > 0
        ? maxImageSizeBytes
        : throw new InvalidOperationException("Image upload settings are invalid.");
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public async Task<ApplicationImageDto> UploadImageAsync(
        Guid applicationId,
        UploadApplicationImageRequest request,
        Guid uploadedBy,
        CancellationToken cancellationToken)
    {
        var application = await applicationRepository.FindByIdAsync(applicationId, cancellationToken)
            ?? throw new ApplicationNotFoundException();

        if (request.Content.Length > _maxImageSizeBytes)
        {
            throw new ImageTooLargeException();
        }

        var contentType = DetectImageContentType(request.Content)
            ?? throw new UnsupportedImageFormatException();

        var image = new ApplicationImage
        {
            Id = Guid.NewGuid(),
            FileName = request.FileName.Trim(),
            ContentType = contentType,
            FileSize = request.Content.LongLength,
            Content = request.Content,
            ApplicationId = application.Id,
            CreatedBy = uploadedBy,
            CreatedAt = timeProvider.GetUtcNow()
        };
        await imageRepository.AddAsync(image, cancellationToken);

        return ToDto(image);
    }

    public async Task<IReadOnlyList<ApplicationImageDto>> GetImagesAsync(
        Guid applicationId,
        CancellationToken cancellationToken)
    {
        _ = await applicationRepository.FindByIdAsync(applicationId, cancellationToken)
            ?? throw new ApplicationNotFoundException();

        var images = await imageRepository.GetByApplicationIdAsync(
            applicationId,
            cancellationToken);
        return images.Select(ToDto).ToArray();
    }

    public async Task<ApplicationImageContentDto> GetImageAsync(
        Guid imageId,
        CancellationToken cancellationToken)
    {
        var image = await imageRepository.FindByIdAsync(imageId, cancellationToken)
            ?? throw new ApplicationImageNotFoundException();

        return new ApplicationImageContentDto(
            image.Id,
            image.ApplicationId,
            image.FileName,
            image.ContentType,
            image.Content);
    }

    public async Task DeleteImageAsync(
        Guid imageId,
        CancellationToken cancellationToken)
    {
        var image = await imageRepository.FindByIdAsync(imageId, cancellationToken)
            ?? throw new ApplicationImageNotFoundException();
        await imageRepository.DeleteAsync(image, cancellationToken);
    }

    private static ApplicationImageDto ToDto(ApplicationImage image) =>
        new(
            image.Id,
            image.ApplicationId,
            image.FileName,
            image.ContentType,
            image.FileSize,
            image.CreatedAt.ToUniversalTime());

    private static string? DetectImageContentType(byte[] content)
    {
        if (content.AsSpan().StartsWith(PngSignature))
        {
            return "image/png";
        }

        if (content.AsSpan().StartsWith(JpegSignature))
        {
            return "image/jpeg";
        }

        return null;
    }
}
