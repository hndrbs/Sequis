using System;
using System.Security.Claims;
using System.Threading;
using Sequis.Api.Controllers;
using Sequis.Application.Interfaces;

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
        Assert.Null(response.Errors);
        Assert.Equal(application, response.Data);
        Assert.Equal(userId, service.CreatedBy);
        Assert.NotNull(service.Request);
    }

    [Fact]
    public async Task Create_returns_unauthorized_when_user_id_is_missing()
    {
        var service = new StubApplicationService(CreateApplication());
        var controller = new ApplicationsController(service)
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
        return new ApplicationsController(service)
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

        public Task<InsuranceApplicationDto> CreateAsync(
            CreateInsuranceApplicationRequest request,
            Guid createdBy,
            CancellationToken cancellationToken)
        {
            Request = request;
            CreatedBy = createdBy;
            return Task.FromResult(application);
        }
    }
}
