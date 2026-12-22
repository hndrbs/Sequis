using Sequis.Domain;

namespace Sequis.Application.Interfaces;

public interface IApplicationRepository
{
    Task<bool> ApplicationNumberExistsAsync(
        string applicationNumber,
        CancellationToken cancellationToken);

    Task AddApplicationAsync(
        InsuranceApplication application,
        CancellationToken cancellationToken);
}
