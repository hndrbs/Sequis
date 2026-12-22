using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sequis.Application.Dto;
using Sequis.Application.Exceptions;
using Sequis.Application.Interfaces;
using Sequis.Domain;
using Sequis.Infrastructure.Persistence;

namespace Sequis.Infrastructure.Repositories;

public sealed class EfApplicationRepository(SequisDbContext context) : IApplicationRepository
{
    public Task<bool> ApplicationNumberExistsAsync(
        string applicationNumber,
        Guid? excludedApplicationId,
        CancellationToken cancellationToken) =>
        context.InsuranceApplications.AnyAsync(
            application =>
                application.ApplicationNumber == applicationNumber
                && (excludedApplicationId == null || application.Id != excludedApplicationId),
            cancellationToken);

    public Task<InsuranceApplication?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        context.InsuranceApplications.FirstOrDefaultAsync(
            application => application.Id == id && !application.IsDeleted,
            cancellationToken);

    public async Task AddApplicationAsync(
        InsuranceApplication application,
        CancellationToken cancellationToken)
    {
        context.InsuranceApplications.Add(application);
        await SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        InsuranceApplication application,
        CancellationToken cancellationToken)
    {
        context.InsuranceApplications.Update(application);
        await SaveChangesAsync(cancellationToken);
    }

    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            throw new DuplicateApplicationNumberException();
        }
    }

    public async Task<(IReadOnlyList<InsuranceApplication> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        ApplicationStatus? status,
        bool sortDescending,
        CancellationToken cancellationToken)
    {
        var query = context.InsuranceApplications
            .AsNoTracking()
            .Where(application => !application.IsDeleted);

        if (status.HasValue)
        {
            var statusValue = status.Value;
            query = query.Where(application => application.Status == statusValue);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var ordered = sortDescending
            ? query.OrderByDescending(application => application.CreatedAt)
                .ThenByDescending(application => application.Id)
            : query.OrderBy(application => application.CreatedAt)
                .ThenBy(application => application.Id);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<ApplicationSummaryDto> GetSummaryAsync(
        CancellationToken cancellationToken)
    {
        var counts = await context.InsuranceApplications
            .AsNoTracking()
            .Where(application => !application.IsDeleted)
            .GroupBy(application => application.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Status, item => item.Count, cancellationToken);

        return new ApplicationSummaryDto(
            counts.Values.Sum(),
            counts.GetValueOrDefault(ApplicationStatus.Approved),
            counts.GetValueOrDefault(ApplicationStatus.Submitted),
            counts.GetValueOrDefault(ApplicationStatus.Rejected));
    }
}
