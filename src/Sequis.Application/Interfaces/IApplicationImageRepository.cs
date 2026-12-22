using Sequis.Domain;

namespace Sequis.Application.Interfaces;

public interface IApplicationImageRepository
{
    Task AddAsync(
        ApplicationImage image,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ApplicationImage>> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken);

    Task<ApplicationImage?> FindByIdAsync(
        Guid imageId,
        CancellationToken cancellationToken);

    Task DeleteAsync(
        ApplicationImage image,
        CancellationToken cancellationToken);
}
