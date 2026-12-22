using Sequis.Application.Dto;
using Sequis.Application.Exceptions;
using Sequis.Application.Interfaces;
using Sequis.Domain;

namespace Sequis.Application.Services;

public sealed class ApplicationService(
    IApplicationRepository repository,
    TimeProvider timeProvider) : IApplicationService
{
    public async Task<InsuranceApplicationDto> CreateAsync(
        CreateInsuranceApplicationRequest request,
        Guid createdBy,
        CancellationToken cancellationToken)
    {
        var applicationNumber = request.ApplicationNumber.Trim();

        if (await repository.ApplicationNumberExistsAsync(applicationNumber, cancellationToken))
        {
            throw new DuplicateApplicationNumberException();
        }

        var application = new InsuranceApplication
        {
            Id = Guid.NewGuid(),
            ApplicationNumber = applicationNumber,
            CustomerName = request.CustomerName.Trim(),
            ProductCode = request.ProductCode.Trim(),
            Premium = request.Premium,
            Status = ApplicationStatus.Submitted,
            CreatedBy = createdBy,
            CreatedAt = timeProvider.GetUtcNow()
        };

        await repository.AddApplicationAsync(application, cancellationToken);

        return ToDto(application);
    }

    public async Task<PagedResult<InsuranceApplicationDto>> GetAllAsync(
        GetInsuranceApplicationsQuery query,
        CancellationToken cancellationToken)
    {
        var page = query.Page;
        var pageSize = query.GetPageSize();
        var sortDescending = query.Sort == ApplicationSort.CreatedAtDesc;
        var sort = sortDescending
            ? "createdAt desc"
            : "createdAt asc";

        var (items, totalItems) = await repository.GetPagedAsync(
            page,
            pageSize,
            query.Status,
            sortDescending,
            cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)pageSize);

        return new PagedResult<InsuranceApplicationDto>(
            items.Select(ToDto).ToArray(),
            new Pagination(
                page,
                pageSize,
                totalItems,
                totalPages,
                query.Status?.ToString(),
                sort));
    }

    private static InsuranceApplicationDto ToDto(InsuranceApplication application) =>
        new(
            application.Id,
            application.ApplicationNumber,
            application.CustomerName,
            application.ProductCode,
            application.Premium,
            application.Status.ToString(),
            application.CreatedAt.ToUniversalTime());
}
