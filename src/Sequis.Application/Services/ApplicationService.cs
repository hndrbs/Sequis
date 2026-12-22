using Sequis.Application.Dto;
using Sequis.Application.Exceptions;
using Sequis.Application.Interfaces;
using Sequis.Domain;

namespace Sequis.Application.Services;

public sealed class ApplicationService(
    IApplicationRepository repository,
    TimeProvider timeProvider,
    PaginationOptions? paginationOptions = null) : IApplicationService
{
    private readonly PaginationOptions _paginationOptions = paginationOptions ?? new PaginationOptions();

    public async Task<InsuranceApplicationDto> CreateAsync(
        CreateInsuranceApplicationRequest request,
        Guid createdBy,
        CancellationToken cancellationToken)
    {
        var applicationNumber = request.ApplicationNumber.Trim();

        if (await repository.ApplicationNumberExistsAsync(applicationNumber, null, cancellationToken))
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
        var pageSize = query.GetPageSize(_paginationOptions.DefaultPageSize);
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

    public Task<ApplicationSummaryDto> GetSummaryAsync(CancellationToken cancellationToken) =>
        repository.GetSummaryAsync(cancellationToken);

    public async Task<InsuranceApplicationDto> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var application = await repository.FindByIdAsync(id, cancellationToken)
            ?? throw new ApplicationNotFoundException();
        return ToDto(application);
    }

    public async Task<InsuranceApplicationDto> UpdateAsync(
        Guid id,
        UpdateInsuranceApplicationRequest request,
        Guid updatedBy,
        CancellationToken cancellationToken)
    {
        var application = await repository.FindByIdAsync(id, cancellationToken)
            ?? throw new ApplicationNotFoundException();

        var applicationNumber = request.ApplicationNumber.Trim();
        if (await repository.ApplicationNumberExistsAsync(
                applicationNumber,
                application.Id,
                cancellationToken))
        {
            throw new DuplicateApplicationNumberException();
        }

        if (request.Status.HasValue)
        {
            application.ChangeStatus(request.Status.Value);
        }

        application.ApplicationNumber = applicationNumber;
        application.CustomerName = request.CustomerName.Trim();
        application.ProductCode = request.ProductCode.Trim();
        application.Premium = request.Premium;
        application.UpdatedBy = updatedBy;
        application.UpdatedAt = timeProvider.GetUtcNow();

        await repository.UpdateAsync(application, cancellationToken);
        return ToDto(application);
    }

    public async Task DeleteAsync(
        Guid id,
        Guid deletedBy,
        CancellationToken cancellationToken)
    {
        var application = await repository.FindByIdAsync(id, cancellationToken)
            ?? throw new ApplicationNotFoundException();

        application.IsDeleted = true;
        application.UpdatedBy = deletedBy;
        application.UpdatedAt = timeProvider.GetUtcNow();
        await repository.UpdateAsync(application, cancellationToken);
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
