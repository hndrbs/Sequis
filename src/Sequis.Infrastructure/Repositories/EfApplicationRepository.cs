using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sequis.Application.Exceptions;
using Sequis.Application.Interfaces;
using Sequis.Domain;
using Sequis.Infrastructure.Persistence;

namespace Sequis.Infrastructure.Repositories;

public sealed class EfApplicationRepository(SequisDbContext context) : IApplicationRepository
{
    public Task<bool> ApplicationNumberExistsAsync(
        string applicationNumber,
        CancellationToken cancellationToken) =>
        context.InsuranceApplications.AnyAsync(
            application => application.ApplicationNumber == applicationNumber,
            cancellationToken);

    public async Task AddApplicationAsync(
        InsuranceApplication application,
        CancellationToken cancellationToken)
    {
        context.InsuranceApplications.Add(application);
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
}
