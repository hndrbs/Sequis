using Sequis.Application.Dto;
using Sequis.Domain;

namespace Sequis.Application.Interfaces;

public interface IApplicationImageRepository
{
    Task AddAsync(
        ApplicationImage image,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ApplicationImageDto>> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken);

    Task<ApplicationImage?> FindByIdAsync(
        Guid imageId,
        CancellationToken cancellationToken);

    Task<bool> DeleteAsync(
        Guid imageId,
        CancellationToken cancellationToken);
}
