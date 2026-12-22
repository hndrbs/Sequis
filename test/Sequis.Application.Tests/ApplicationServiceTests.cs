using Sequis.Application.Dto;
using Sequis.Application.Exceptions;
using Sequis.Application.Interfaces;
using Sequis.Application.Services;
using Sequis.Domain;

namespace Sequis.Application.Tests;

public sealed class ApplicationServiceTests
{
    [Fact]
    public async Task CreateAsync_saves_application_with_generated_id_and_submitted_status()
    {
        var fixture = new ApplicationFixture();
        var createdBy = Guid.NewGuid();

        var result = await fixture.Service.CreateAsync(
            new CreateInsuranceApplicationRequest
            {
                ApplicationNumber = " APP-2026-0001 ",
                CustomerName = " Alice Tan ",
                ProductCode = " LIFE-01 ",
                Premium = 1500.50m
            },
            createdBy,
            CancellationToken.None);

        var application = Assert.Single(fixture.Repository.Applications);
        Assert.NotEqual(Guid.Empty, application.Id);
        Assert.Equal(result.Id, application.Id);
        Assert.Equal("APP-2026-0001", application.ApplicationNumber);
        Assert.Equal("Alice Tan", application.CustomerName);
        Assert.Equal("LIFE-01", application.ProductCode);
        Assert.Equal(1500.50m, application.Premium);
        Assert.Equal(ApplicationStatus.Submitted, application.Status);
        Assert.Equal(createdBy, application.CreatedBy);
        Assert.Equal(ApplicationFixture.Now, application.CreatedAt);
        Assert.Equal("Submitted", result.Status);
        Assert.Equal(application.Id, result.Id);
    }

    [Fact]
    public async Task CreateAsync_generates_unique_ids()
    {
        var fixture = new ApplicationFixture();
        var createdBy = Guid.NewGuid();

        var first = await fixture.Service.CreateAsync(
            CreateRequest("APP-2026-0001"),
            createdBy,
            CancellationToken.None);
        var second = await fixture.Service.CreateAsync(
            CreateRequest("APP-2026-0002"),
            createdBy,
            CancellationToken.None);

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(2, fixture.Repository.Applications.Count);
    }

    [Fact]
    public async Task CreateAsync_rejects_duplicate_application_number_without_changing_existing()
    {
        var fixture = new ApplicationFixture();
        var createdBy = Guid.NewGuid();
        await fixture.Service.CreateAsync(
            CreateRequest("APP-2026-0001"),
            createdBy,
            CancellationToken.None);
        var existing = Assert.Single(fixture.Repository.Applications);

        await Assert.ThrowsAsync<DuplicateApplicationNumberException>(() =>
            fixture.Service.CreateAsync(
                CreateRequest("APP-2026-0001"),
                createdBy,
                CancellationToken.None));

        var unchanged = Assert.Single(fixture.Repository.Applications);
        Assert.Same(existing, unchanged);
        Assert.Equal("Alice Tan", unchanged.CustomerName);
    }

    private static CreateInsuranceApplicationRequest CreateRequest(string applicationNumber) =>
        new()
        {
            ApplicationNumber = applicationNumber,
            CustomerName = "Alice Tan",
            ProductCode = "LIFE-01",
            Premium = 1000m
        };

    private sealed class ApplicationFixture
    {
        public static readonly DateTimeOffset Now =
            new(2026, 12, 22, 3, 0, 0, TimeSpan.Zero);

        public InMemoryApplicationRepository Repository { get; } = new();
        public ApplicationService Service { get; }

        public ApplicationFixture()
        {
            Service = new ApplicationService(Repository, new FixedTimeProvider(Now));
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class InMemoryApplicationRepository : IApplicationRepository
    {
        public List<InsuranceApplication> Applications { get; } = [];

        public Task<bool> ApplicationNumberExistsAsync(
            string applicationNumber,
            CancellationToken cancellationToken) =>
            Task.FromResult(Applications.Any(application =>
                application.ApplicationNumber == applicationNumber));

        public Task AddApplicationAsync(
            InsuranceApplication application,
            CancellationToken cancellationToken)
        {
            Applications.Add(application);
            return Task.CompletedTask;
        }
    }
}
