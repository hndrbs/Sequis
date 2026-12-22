using Sequis.Application.Dto;

namespace Sequis.Application.Interfaces;

public interface IApplicationService
{
    Task<InsuranceApplicationDto> CreateAsync(
        CreateInsuranceApplicationRequest request,
        Guid createdBy,
        CancellationToken cancellationToken);

    Task<PagedResult<InsuranceApplicationDto>> GetAllAsync(
        GetInsuranceApplicationsQuery query,
        CancellationToken cancellationToken);
}
