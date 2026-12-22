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

    /// <summary>Retrieves an insurance application by ID.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<InsuranceApplicationDto>>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var application = await applicationService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<InsuranceApplicationDto>.Success(application));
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

    /// <summary>Updates an existing insurance application.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<InsuranceApplicationDto>>> Update(
        Guid id,
        UpdateInsuranceApplicationRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var application = await applicationService.UpdateAsync(
            id,
            request,
            userId,
            cancellationToken);
        return Ok(ApiResponse<InsuranceApplicationDto>.Success(application));
    }

    /// <summary>Deletes an insurance application.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        await applicationService.DeleteAsync(id, userId, cancellationToken);
        return NoContent();
    }
}
