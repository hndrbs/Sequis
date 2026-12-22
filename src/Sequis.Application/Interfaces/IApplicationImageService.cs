using Sequis.Application.Dto;

namespace Sequis.Application.Interfaces;

public interface IApplicationImageService
{
    Task<ApplicationImageDto> UploadImageAsync(
        Guid applicationId,
        UploadApplicationImageRequest request,
        Guid uploadedBy,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ApplicationImageDto>> GetImagesAsync(
        Guid applicationId,
        CancellationToken cancellationToken);

    Task<ApplicationImageContentDto> GetImageAsync(
        Guid imageId,
        CancellationToken cancellationToken);

    Task DeleteImageAsync(
        Guid imageId,
        CancellationToken cancellationToken);
}
