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

    Task<ApplicationSummaryDto> GetSummaryAsync(CancellationToken cancellationToken);

    Task<InsuranceApplicationDto> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<InsuranceApplicationDto> UpdateAsync(
        Guid id,
        UpdateInsuranceApplicationRequest request,
        Guid updatedBy,
        CancellationToken cancellationToken);

    Task DeleteAsync(
        Guid id,
        Guid deletedBy,
        CancellationToken cancellationToken);
}
