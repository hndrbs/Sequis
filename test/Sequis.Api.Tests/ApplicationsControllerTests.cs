using System;
using System.Security.Claims;
using System.Threading;
using Sequis.Api.Controllers;
using Sequis.Application.Interfaces;
using Sequis.Domain;

namespace Sequis.Api.Tests;

public sealed class ApplicationsControllerTests
{
    [Fact]
    public async Task Create_returns_created_response_with_application()
    {
        var userId = Guid.NewGuid();
        var application = CreateApplication();
        var service = new StubApplicationService(application);
        var controller = CreateController(service, userId);

        var result = await controller.Create(CreateRequest(), CancellationToken.None);

        var created = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(201, created.StatusCode);
        var response = Assert.IsType<ApiResponse<InsuranceApplicationDto>>(created.Value);
        Assert.Equal(application, response.Data);
        Assert.Equal(userId, service.CreatedBy);
        Assert.NotNull(service.Request);
    }

    [Fact]
    public async Task GetAll_returns_paginated_response()
    {
        var application = CreateApplication();
        var pagination = new Pagination(2, 5, 12, 3, "Submitted", "createdAt asc");
        var service = new StubApplicationService(application)
        {
            PageResult = new PagedResult<InsuranceApplicationDto>([application], pagination)
        };
        var controller = CreateController(service, Guid.NewGuid());
        var query = new GetInsuranceApplicationsQuery
        {
            Page = 2,
            Items = 5,
            Status = ApplicationStatus.Submitted,
            Sort = ApplicationSort.CreatedAtAsc
        };

        var result = await controller.GetAll(query, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<IReadOnlyList<InsuranceApplicationDto>>>(ok.Value);
        Assert.Equal([application], response.Data);
        Assert.Equal(pagination, response.Pagination);
        Assert.Same(query, service.Query);
    }

    [Fact]
    public async Task GetById_returns_application_response()
    {
        var application = CreateApplication();
        var service = new StubApplicationService(application);
        var controller = CreateController(service, Guid.NewGuid());

        var result = await controller.GetById(application.Id, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<InsuranceApplicationDto>>(ok.Value);
        Assert.Equal(application, response.Data);
        Assert.Equal(application.Id, service.RequestedId);
    }

    [Fact]
    public async Task Update_returns_updated_application_response()
    {
        var application = CreateApplication();
        var service = new StubApplicationService(application);
        var userId = Guid.NewGuid();
        var controller = CreateController(service, userId);
        var request = new UpdateInsuranceApplicationRequest
        {
            ApplicationNumber = "APP-2026-0001",
            CustomerName = "Bob Lim",
            ProductCode = "HEALTH-02",
            Premium = 2500m
        };

        var result = await controller.Update(
            application.Id,
            request,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<InsuranceApplicationDto>>(ok.Value);
        Assert.Equal(application, response.Data);
        Assert.Equal(application.Id, service.RequestedId);
        Assert.Same(request, service.UpdateRequest);
        Assert.Equal(userId, service.UpdatedBy);
    }

    [Fact]
    public async Task Delete_returns_no_content()
    {
        var application = CreateApplication();
        var service = new StubApplicationService(application);
        var userId = Guid.NewGuid();
        var controller = CreateController(service, userId);

        var result = await controller.Delete(application.Id, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(application.Id, service.RequestedId);
        Assert.Equal(userId, service.DeletedBy);
    }

    [Fact]
    public async Task GetImages_returns_image_metadata_response()
    {
        var applicationId = Guid.NewGuid();
        var images = new List<ApplicationImageDto>
        {
            new(
                Guid.NewGuid(),
                applicationId,
                "photo.png",
                "image/png",
                12,
                DateTimeOffset.UtcNow)
        };
        var applicationService = new StubApplicationService(CreateApplication());
        var imageService = new StubApplicationImageService { Images = images };
        var controller = new ApplicationsController(applicationService, imageService);

        var result = await controller.GetImages(applicationId, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<IReadOnlyList<ApplicationImageDto>>>(ok.Value);
        Assert.Equal(images, response.Data);
        Assert.Equal(applicationId, imageService.RequestedApplicationId);
    }

    [Fact]
    public async Task Create_returns_unauthorized_when_user_id_is_missing()
    {
        var service = new StubApplicationService(CreateApplication());
        var controller = new ApplicationsController(service, new StubApplicationImageService())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        var result = await controller.Create(CreateRequest(), CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(result.Result);
        Assert.Null(service.Request);
    }

    private static ApplicationsController CreateController(
        IApplicationService service,
        Guid userId)
    {
        var identity = new ClaimsIdentity([new Claim("sub", userId.ToString())], "Test");
        return new ApplicationsController(service, new StubApplicationImageService())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            }
        };
    }

    private static CreateInsuranceApplicationRequest CreateRequest() =>
        new()
        {
            ApplicationNumber = "APP-2026-0001",
            CustomerName = "Alice Tan",
            ProductCode = "LIFE-01",
            Premium = 1500.50m
        };

    private static InsuranceApplicationDto CreateApplication() =>
        new(
            Guid.NewGuid(),
            "APP-2026-0001",
            "Alice Tan",
            "LIFE-01",
            1500.50m,
            "Submitted",
            DateTimeOffset.UtcNow);

    private sealed class StubApplicationService(InsuranceApplicationDto application)
        : IApplicationService
    {
        public CreateInsuranceApplicationRequest? Request { get; private set; }
        public Guid CreatedBy { get; private set; }
        public GetInsuranceApplicationsQuery? Query { get; private set; }
        public Guid RequestedId { get; private set; }
        public UpdateInsuranceApplicationRequest? UpdateRequest { get; private set; }
        public Guid UpdatedBy { get; private set; }
        public Guid DeletedBy { get; private set; }
        public PagedResult<InsuranceApplicationDto> PageResult { get; init; } = new(
            [],
            new Pagination(
                1,
                10,
                0,
                0,
                null,
                "createdAt desc"));

        public Task<InsuranceApplicationDto> CreateAsync(
            CreateInsuranceApplicationRequest request,
            Guid createdBy,
            CancellationToken cancellationToken)
        {
            Request = request;
            CreatedBy = createdBy;
            return Task.FromResult(application);
        }

        public Task<PagedResult<InsuranceApplicationDto>> GetAllAsync(
            GetInsuranceApplicationsQuery query,
            CancellationToken cancellationToken)
        {
            Query = query;
            return Task.FromResult(PageResult);
        }

        public Task<InsuranceApplicationDto> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
        {
            RequestedId = id;
            return Task.FromResult(application);
        }

        public Task<InsuranceApplicationDto> UpdateAsync(
            Guid id,
            UpdateInsuranceApplicationRequest request,
            Guid updatedBy,
            CancellationToken cancellationToken)
        {
            RequestedId = id;
            UpdateRequest = request;
            UpdatedBy = updatedBy;
            return Task.FromResult(application);
        }

        public Task DeleteAsync(
            Guid id,
            Guid deletedBy,
            CancellationToken cancellationToken)
        {
            RequestedId = id;
            DeletedBy = deletedBy;
            return Task.CompletedTask;
        }
    }

    private sealed class StubApplicationImageService : IApplicationImageService
    {
        public Guid RequestedApplicationId { get; private set; }
        public IReadOnlyList<ApplicationImageDto> Images { get; init; } = [];

        public Task<ApplicationImageDto> UploadImageAsync(
            Guid applicationId,
            UploadApplicationImageRequest request,
            Guid uploadedBy,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<ApplicationImageDto>> GetImagesAsync(
            Guid applicationId,
            CancellationToken cancellationToken)
        {
            RequestedApplicationId = applicationId;
            return Task.FromResult(Images);
        }

        public Task<ApplicationImageContentDto> GetImageAsync(
            Guid imageId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task DeleteImageAsync(
            Guid imageId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
