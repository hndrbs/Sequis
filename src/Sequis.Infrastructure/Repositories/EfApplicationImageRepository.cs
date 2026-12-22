using Microsoft.EntityFrameworkCore;
using Sequis.Application.Dto;
using Sequis.Application.Interfaces;
using Sequis.Domain;
using Sequis.Infrastructure.Persistence;

namespace Sequis.Infrastructure.Repositories;

public sealed class EfApplicationImageRepository(SequisDbContext context) : IApplicationImageRepository
{
    public async Task AddAsync(
        ApplicationImage image,
        CancellationToken cancellationToken)
    {
        context.ApplicationImages.Add(image);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ApplicationImageDto>> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken) =>
        await context.ApplicationImages
            .AsNoTracking()
            .Where(image => image.ApplicationId == applicationId)
            .OrderBy(image => image.CreatedAt)
            .ThenBy(image => image.Id)
            .Select(image => new ApplicationImageDto(
                image.Id,
                image.ApplicationId,
                image.FileName,
                image.ContentType,
                image.FileSize,
                image.CreatedAt.ToUniversalTime()))
            .ToListAsync(cancellationToken);

    public Task<ApplicationImage?> FindByIdAsync(
        Guid imageId,
        CancellationToken cancellationToken) =>
        context.ApplicationImages
            .AsNoTracking()
            .FirstOrDefaultAsync(
                image => image.Id == imageId && !image.Application.IsDeleted,
                cancellationToken);

    public async Task<bool> DeleteAsync(
        Guid imageId,
        CancellationToken cancellationToken)
    {
        var deletedCount = await context.ApplicationImages
            .Where(image => image.Id == imageId
                && context.InsuranceApplications.Any(application =>
                    application.Id == image.ApplicationId && !application.IsDeleted))
            .ExecuteDeleteAsync(cancellationToken);
        return deletedCount > 0;
    }
}
