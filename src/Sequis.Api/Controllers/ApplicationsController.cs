using Microsoft.AspNetCore.Mvc;
using Sequis.Api.Contracts;
using Sequis.Api.Extensions;
using Sequis.Application.Dto;
using Sequis.Application.Interfaces;

namespace Sequis.Api.Controllers;

/// <summary>Handles insurance application requests.</summary>
[ApiController]
[Route("api/applications")]
public sealed class ApplicationsController(IApplicationService applicationService) : ControllerBase
{
    /// <summary>Retrieves insurance applications with pagination.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InsuranceApplicationDto>>>> GetAll(
        [FromQuery] GetInsuranceApplicationsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await applicationService.GetAllAsync(query, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<InsuranceApplicationDto>>.Success(
            result.Data,
            result.Pagination));
    }

    /// <summary>Creates a new insurance application.</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<InsuranceApplicationDto>>> Create(
        CreateInsuranceApplicationRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var application = await applicationService.CreateAsync(
            request,
            userId,
            cancellationToken);
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<InsuranceApplicationDto>.Success(application));
    }
}
