using Sequis.Application.Dto;

namespace Sequis.Application.Interfaces;

public interface IApplicationService
{
    Task<InsuranceApplicationDto> CreateAsync(
        CreateInsuranceApplicationRequest request,
        Guid createdBy,
        CancellationToken cancellationToken);
}
