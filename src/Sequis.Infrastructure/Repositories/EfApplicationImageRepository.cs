using Microsoft.EntityFrameworkCore;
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

    public async Task<IReadOnlyList<ApplicationImage>> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken) =>
        await context.ApplicationImages
            .AsNoTracking()
            .Where(image => image.ApplicationId == applicationId)
            .OrderBy(image => image.CreatedAt)
            .ThenBy(image => image.Id)
            .ToListAsync(cancellationToken);

    public Task<ApplicationImage?> FindByIdAsync(
        Guid imageId,
        CancellationToken cancellationToken) =>
        context.ApplicationImages
            .AsNoTracking()
            .FirstOrDefaultAsync(
                image => image.Id == imageId && !image.Application.IsDeleted,
                cancellationToken);

    public async Task DeleteAsync(
        ApplicationImage image,
        CancellationToken cancellationToken)
    {
        context.ApplicationImages.Remove(image);
        await context.SaveChangesAsync(cancellationToken);
    }
}
