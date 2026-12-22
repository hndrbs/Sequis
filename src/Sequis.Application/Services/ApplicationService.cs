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

        return new InsuranceApplicationDto(
            application.Id,
            application.ApplicationNumber,
            application.CustomerName,
            application.ProductCode,
            application.Premium,
            application.Status.ToString(),
            application.CreatedAt.ToUniversalTime());
    }
}
