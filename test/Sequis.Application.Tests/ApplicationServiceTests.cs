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

        var before = DateTimeOffset.UtcNow;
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
        var after = DateTimeOffset.UtcNow;

        var application = Assert.Single(fixture.Repository.Applications);
        Assert.NotEqual(Guid.Empty, application.Id);
        Assert.Equal(result.Id, application.Id);
        Assert.Equal("APP-2026-0001", application.ApplicationNumber);
        Assert.Equal("Alice Tan", application.CustomerName);
        Assert.Equal("LIFE-01", application.ProductCode);
        Assert.Equal(1500.50m, application.Premium);
        Assert.Equal(ApplicationStatus.Submitted, application.Status);
        Assert.Equal(createdBy, application.CreatedBy);
        Assert.InRange(application.CreatedAt, before, after);
        Assert.Equal("Submitted", result.Status);
        Assert.Equal(application.Id, result.Id);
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

    [Fact]
    public async Task GetAllAsync_returns_paginated_result_with_metadata()
    {
        var fixture = new ApplicationFixture();
        fixture.Repository.Applications.AddRange(
        [
            CreateStoredApplication(
                "APP-2026-0001",
                ApplicationFixture.Now.AddDays(-2),
                ApplicationStatus.Approved),
            CreateStoredApplication(
                "APP-2026-0002",
                ApplicationFixture.Now.AddDays(-1),
                ApplicationStatus.Submitted),
            CreateStoredApplication(
                "APP-2026-0003",
                ApplicationFixture.Now,
                ApplicationStatus.Submitted)
        ]);

        var result = await fixture.Service.GetAllAsync(
            new GetInsuranceApplicationsQuery
            {
                Page = 1,
                PageSize = 2,
                Sort = ApplicationSort.CreatedAtDesc
            },
            CancellationToken.None);

        Assert.Equal(
            ["APP-2026-0003", "APP-2026-0002"],
            result.Data.Select(item => item.ApplicationNumber).ToArray());
        Assert.Equal(1, result.Pagination.Page);
        Assert.Equal(2, result.Pagination.PageSize);
        Assert.Equal(3, result.Pagination.TotalItems);
        Assert.Equal(2, result.Pagination.TotalPages);
        Assert.Null(result.Pagination.Status);
        Assert.Equal("createdAt desc", result.Pagination.Sort);
    }

    [Fact]
    public async Task GetAllAsync_applies_status_filter_and_ascending_sort()
    {
        var fixture = new ApplicationFixture();
        fixture.Repository.Applications.AddRange(
        [
            CreateStoredApplication(
                "APP-2026-0001",
                ApplicationFixture.Now.AddDays(-2),
                ApplicationStatus.Approved),
            CreateStoredApplication(
                "APP-2026-0002",
                ApplicationFixture.Now.AddDays(-1),
                ApplicationStatus.Approved),
            CreateStoredApplication(
                "APP-2026-0003",
                ApplicationFixture.Now,
                ApplicationStatus.Submitted)
        ]);

        var result = await fixture.Service.GetAllAsync(
            new GetInsuranceApplicationsQuery
            {
                Page = 1,
                PageSize = 5,
                Status = ApplicationStatus.Approved,
                Sort = ApplicationSort.CreatedAtAsc
            },
            CancellationToken.None);

        Assert.Equal(
            ["APP-2026-0001", "APP-2026-0002"],
            result.Data.Select(item => item.ApplicationNumber).ToArray());
        Assert.Equal(5, result.Pagination.PageSize);
        Assert.Equal("Approved", result.Pagination.Status);
        Assert.Equal("createdAt asc", result.Pagination.Sort);
    }

    [Fact]
    public async Task GetAllAsync_returns_empty_page_when_no_applications_exist()
    {
        var fixture = new ApplicationFixture();

        var result = await fixture.Service.GetAllAsync(
            new GetInsuranceApplicationsQuery(),
            CancellationToken.None);

        Assert.Empty(result.Data);
        Assert.Equal(1, result.Pagination.Page);
        Assert.Equal(10, result.Pagination.PageSize);
        Assert.Equal(0, result.Pagination.TotalItems);
        Assert.Equal(0, result.Pagination.TotalPages);
        Assert.Null(result.Pagination.Status);
        Assert.Equal("createdAt desc", result.Pagination.Sort);
    }

    [Fact]
    public async Task GetSummaryAsync_counts_active_applications_by_status()
    {
        var fixture = new ApplicationFixture();
        var deleted = CreateStoredApplication(
            "APP-2026-0005",
            ApplicationFixture.Now,
            ApplicationStatus.Submitted);
        deleted.IsDeleted = true;
        fixture.Repository.Applications.AddRange(
        [
            CreateStoredApplication(
                "APP-2026-0001",
                ApplicationFixture.Now,
                ApplicationStatus.Submitted),
            CreateStoredApplication(
                "APP-2026-0002",
                ApplicationFixture.Now,
                ApplicationStatus.Approved),
            CreateStoredApplication(
                "APP-2026-0003",
                ApplicationFixture.Now,
                ApplicationStatus.Rejected),
            CreateStoredApplication(
                "APP-2026-0004",
                ApplicationFixture.Now,
                ApplicationStatus.Underwriting),
            deleted
        ]);

        var summary = await fixture.Service.GetSummaryAsync(CancellationToken.None);

        Assert.Equal(4, summary.TotalCount);
        Assert.Equal(1, summary.ApprovedCount);
        Assert.Equal(1, summary.SubmittedCount);
        Assert.Equal(1, summary.RejectedCount);
    }

    [Fact]
    public async Task GetByIdAsync_returns_application_details()
    {
        var fixture = new ApplicationFixture();
        var stored = CreateStoredApplication(
            "APP-2026-0001",
            ApplicationFixture.Now,
            ApplicationStatus.Submitted);
        fixture.Repository.Applications.Add(stored);

        var result = await fixture.Service.GetByIdAsync(stored.Id, CancellationToken.None);

        Assert.Equal(stored.Id, result.Id);
        Assert.Equal("APP-2026-0001", result.ApplicationNumber);
        Assert.Equal("Alice Tan", result.CustomerName);
        Assert.Equal("LIFE-01", result.ProductCode);
        Assert.Equal(1000m, result.Premium);
        Assert.Equal("Submitted", result.Status);
    }

    [Fact]
    public async Task GetByIdAsync_throws_when_application_does_not_exist()
    {
        var fixture = new ApplicationFixture();

        await Assert.ThrowsAsync<ApplicationNotFoundException>(() =>
            fixture.Service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_updates_application_and_audit_fields()
    {
        var fixture = new ApplicationFixture();
        var stored = CreateStoredApplication(
            "APP-2026-0001",
            ApplicationFixture.Now.AddDays(-1),
            ApplicationStatus.Submitted);
        fixture.Repository.Applications.Add(stored);
        var updatedBy = Guid.NewGuid();

        var before = DateTimeOffset.UtcNow;
        var result = await fixture.Service.UpdateAsync(
            stored.Id,
            new UpdateInsuranceApplicationRequest
            {
                ApplicationNumber = " APP-2026-0099 ",
                CustomerName = " Bob Lim ",
                ProductCode = " HEALTH-02 ",
                Premium = 2500.75m
            },
            updatedBy,
            CancellationToken.None);
        var after = DateTimeOffset.UtcNow;

        Assert.Equal("APP-2026-0099", stored.ApplicationNumber);
        Assert.Equal("Bob Lim", stored.CustomerName);
        Assert.Equal("HEALTH-02", stored.ProductCode);
        Assert.Equal(2500.75m, stored.Premium);
        Assert.Equal(updatedBy, stored.UpdatedBy);
        Assert.InRange(stored.UpdatedAt!.Value, before, after);
        Assert.Equal("APP-2026-0099", result.ApplicationNumber);
        Assert.Equal("Bob Lim", result.CustomerName);
    }

    [Fact]
    public async Task UpdateAsync_rejects_duplicate_number_without_changing_application()
    {
        var fixture = new ApplicationFixture();
        var first = CreateStoredApplication(
            "APP-2026-0001",
            ApplicationFixture.Now.AddDays(-2),
            ApplicationStatus.Submitted);
        var second = CreateStoredApplication(
            "APP-2026-0002",
            ApplicationFixture.Now.AddDays(-1),
            ApplicationStatus.Submitted);
        fixture.Repository.Applications.AddRange([first, second]);

        await Assert.ThrowsAsync<DuplicateApplicationNumberException>(() =>
            fixture.Service.UpdateAsync(
                second.Id,
                new UpdateInsuranceApplicationRequest
                {
                    ApplicationNumber = "APP-2026-0001",
                    CustomerName = "Changed Name",
                    ProductCode = "LIFE-02",
                    Premium = 2000m
                },
                Guid.NewGuid(),
                CancellationToken.None));

        Assert.Equal("APP-2026-0002", second.ApplicationNumber);
        Assert.Equal("Alice Tan", second.CustomerName);
        Assert.Null(second.UpdatedAt);
    }

    [Fact]
    public async Task UpdateAsync_throws_when_application_does_not_exist()
    {
        var fixture = new ApplicationFixture();

        await Assert.ThrowsAsync<ApplicationNotFoundException>(() =>
            fixture.Service.UpdateAsync(
                Guid.NewGuid(),
                new UpdateInsuranceApplicationRequest
                {
                    ApplicationNumber = "APP-2026-0001",
                    CustomerName = "Alice Tan",
                    ProductCode = "LIFE-01",
                    Premium = 1000m
                },
                Guid.NewGuid(),
                CancellationToken.None));
    }

    [Theory]
    [InlineData(ApplicationStatus.Submitted, ApplicationStatus.Underwriting)]
    [InlineData(ApplicationStatus.Underwriting, ApplicationStatus.Approved)]
    [InlineData(ApplicationStatus.Underwriting, ApplicationStatus.Rejected)]
    public async Task UpdateAsync_applies_valid_status_transition(
        ApplicationStatus currentStatus,
        ApplicationStatus nextStatus)
    {
        var fixture = new ApplicationFixture();
        var stored = CreateStoredApplication(
            "APP-2026-0001",
            ApplicationFixture.Now.AddDays(-1),
            currentStatus);
        fixture.Repository.Applications.Add(stored);

        var result = await fixture.Service.UpdateAsync(
            stored.Id,
            new UpdateInsuranceApplicationRequest
            {
                ApplicationNumber = "APP-2026-0001",
                CustomerName = "Alice Tan",
                ProductCode = "LIFE-01",
                Premium = 1000m,
                Status = nextStatus
            },
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.Equal(nextStatus, stored.Status);
        Assert.Equal(nextStatus.ToString(), result.Status);
    }

    [Theory]
    [InlineData(ApplicationStatus.Submitted, ApplicationStatus.Approved)]
    [InlineData(ApplicationStatus.Underwriting, ApplicationStatus.Submitted)]
    [InlineData(ApplicationStatus.Approved, ApplicationStatus.Underwriting)]
    [InlineData(ApplicationStatus.Rejected, ApplicationStatus.Approved)]
    public async Task UpdateAsync_rejects_invalid_status_transition_without_changes(
        ApplicationStatus currentStatus,
        ApplicationStatus nextStatus)
    {
        var fixture = new ApplicationFixture();
        var stored = CreateStoredApplication(
            "APP-2026-0001",
            ApplicationFixture.Now.AddDays(-1),
            currentStatus);
        fixture.Repository.Applications.Add(stored);

        await Assert.ThrowsAsync<InvalidApplicationStatusTransitionException>(() =>
            fixture.Service.UpdateAsync(
                stored.Id,
                new UpdateInsuranceApplicationRequest
                {
                    ApplicationNumber = "APP-2026-0099",
                    CustomerName = "Changed Name",
                    ProductCode = "LIFE-02",
                    Premium = 2000m,
                    Status = nextStatus
                },
                Guid.NewGuid(),
                CancellationToken.None));

        Assert.Equal(currentStatus, stored.Status);
        Assert.Equal("APP-2026-0001", stored.ApplicationNumber);
        Assert.Equal("Alice Tan", stored.CustomerName);
        Assert.Equal(1000m, stored.Premium);
        Assert.Null(stored.UpdatedAt);
    }

    [Fact]
    public async Task UpdateAsync_allows_same_status()
    {
        var fixture = new ApplicationFixture();
        var stored = CreateStoredApplication(
            "APP-2026-0001",
            ApplicationFixture.Now.AddDays(-1),
            ApplicationStatus.Approved);
        fixture.Repository.Applications.Add(stored);

        var result = await fixture.Service.UpdateAsync(
            stored.Id,
            new UpdateInsuranceApplicationRequest
            {
                ApplicationNumber = "APP-2026-0001",
                CustomerName = "Bob Lim",
                ProductCode = "LIFE-01",
                Premium = 1200m,
                Status = ApplicationStatus.Approved
            },
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.Equal(ApplicationStatus.Approved, stored.Status);
        Assert.Equal("Bob Lim", stored.CustomerName);
        Assert.Equal("Approved", result.Status);
    }

    [Fact]
    public async Task DeleteAsync_soft_deletes_application()
    {
        var fixture = new ApplicationFixture();
        var stored = CreateStoredApplication(
            "APP-2026-0001",
            ApplicationFixture.Now,
            ApplicationStatus.Submitted);
        fixture.Repository.Applications.Add(stored);
        var deletedBy = Guid.NewGuid();

        var before = DateTimeOffset.UtcNow;
        await fixture.Service.DeleteAsync(stored.Id, deletedBy, CancellationToken.None);
        var after = DateTimeOffset.UtcNow;

        Assert.True(stored.IsDeleted);
        Assert.Equal(deletedBy, stored.UpdatedBy);
        Assert.InRange(stored.UpdatedAt!.Value, before, after);
        var page = await fixture.Service.GetAllAsync(
            new GetInsuranceApplicationsQuery(),
            CancellationToken.None);
        Assert.Empty(page.Data);
    }

    [Fact]
    public async Task DeleteAsync_throws_when_application_does_not_exist()
    {
        var fixture = new ApplicationFixture();

        await Assert.ThrowsAsync<ApplicationNotFoundException>(() =>
            fixture.Service.DeleteAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None));
    }

    private static CreateInsuranceApplicationRequest CreateRequest(string applicationNumber) =>
        new()
        {
            ApplicationNumber = applicationNumber,
            CustomerName = "Alice Tan",
            ProductCode = "LIFE-01",
            Premium = 1000m
        };

    private static InsuranceApplication CreateStoredApplication(
        string applicationNumber,
        DateTimeOffset createdAt,
        ApplicationStatus status)
    {
        var application = new InsuranceApplication
        {
            Id = Guid.NewGuid(),
            ApplicationNumber = applicationNumber,
            CustomerName = "Alice Tan",
            ProductCode = "LIFE-01",
            Premium = 1000m,
            CreatedBy = Guid.NewGuid(),
            CreatedAt = createdAt
        };

        if (status is ApplicationStatus.Underwriting
            or ApplicationStatus.Approved
            or ApplicationStatus.Rejected)
        {
            application.ChangeStatus(ApplicationStatus.Underwriting);
        }

        if (status is ApplicationStatus.Approved or ApplicationStatus.Rejected)
        {
            application.ChangeStatus(status);
        }

        return application;
    }

    private sealed class ApplicationFixture
    {
        public static readonly DateTimeOffset Now =
            new(2026, 12, 22, 3, 0, 0, TimeSpan.Zero);

        public InMemoryApplicationRepository Repository { get; } = new();
        public ApplicationService Service { get; }

        public ApplicationFixture()
        {
            Service = new ApplicationService(Repository);
        }
    }

    private sealed class InMemoryApplicationRepository : IApplicationRepository
    {
        public List<InsuranceApplication> Applications { get; } = [];

        public Task<bool> ApplicationNumberExistsAsync(
            string applicationNumber,
            Guid? excludedApplicationId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Applications.Any(application =>
                application.ApplicationNumber == applicationNumber
                && (excludedApplicationId == null || application.Id != excludedApplicationId)));

        public Task<InsuranceApplication?> FindByIdAsync(
            Guid id,
            CancellationToken cancellationToken) =>
            Task.FromResult(Applications.SingleOrDefault(application =>
                application.Id == id && !application.IsDeleted));

        public Task AddApplicationAsync(
            InsuranceApplication application,
            CancellationToken cancellationToken)
        {
            Applications.Add(application);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(
            InsuranceApplication application,
            CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task<(IReadOnlyList<InsuranceApplication> Items, int TotalCount)> GetPagedAsync(
            int page,
            int pageSize,
            ApplicationStatus? status,
            bool sortDescending,
            CancellationToken cancellationToken)
        {
            IEnumerable<InsuranceApplication> query =
                Applications.Where(application => !application.IsDeleted);

            if (status.HasValue)
            {
                query = query.Where(application => application.Status == status.Value);
            }

            var totalCount = query.Count();
            var ordered = sortDescending
                ? query.OrderByDescending(application => application.CreatedAt)
                : query.OrderBy(application => application.CreatedAt);
            var items = ordered
                .ThenBy(application => application.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToArray();

            return Task.FromResult<(IReadOnlyList<InsuranceApplication>, int)>((items, totalCount));
        }

        public Task<ApplicationSummaryDto> GetSummaryAsync(CancellationToken cancellationToken)
        {
            var active = Applications.Where(application => !application.IsDeleted).ToArray();
            return Task.FromResult(new ApplicationSummaryDto(
                active.Length,
                active.Count(application => application.Status == ApplicationStatus.Approved),
                active.Count(application => application.Status == ApplicationStatus.Submitted),
                active.Count(application => application.Status == ApplicationStatus.Rejected)));
        }
    }
}
