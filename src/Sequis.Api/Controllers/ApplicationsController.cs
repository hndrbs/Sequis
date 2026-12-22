using Microsoft.AspNetCore.Mvc;
using Sequis.Api.Contracts;
using Sequis.Api.Extensions;
using Sequis.Application.Dto;
using Sequis.Application.Exceptions;
using Sequis.Application.Interfaces;

namespace Sequis.Api.Controllers;

/// <summary>Handles insurance application requests.</summary>
[ApiController]
[Route("api/applications")]
public sealed class ApplicationsController(
    IApplicationService applicationService,
    IApplicationImageService applicationImageService) : ControllerBase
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

    /// <summary>Retrieves counts of insurance applications by status.</summary>
    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponse<ApplicationSummaryDto>>> GetSummary(
        CancellationToken cancellationToken)
    {
        var summary = await applicationService.GetSummaryAsync(cancellationToken);
        return Ok(ApiResponse<ApplicationSummaryDto>.Success(summary));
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
        var application = await applicationService.CreateAsync(
            request,
            User.GetUserId(),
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
        var application = await applicationService.UpdateAsync(
            id,
            request,
            User.GetUserId(),
            cancellationToken);
        return Ok(ApiResponse<InsuranceApplicationDto>.Success(application));
    }

    /// <summary>Deletes an insurance application.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await applicationService.DeleteAsync(id, User.GetUserId(), cancellationToken);
        return NoContent();
    }

    /// <summary>Retrieves image metadata for an insurance application.</summary>
    [HttpGet("{id:guid}/images")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ApplicationImageDto>>>> GetImages(
        Guid id,
        CancellationToken cancellationToken)
    {
        var images = await applicationImageService.GetImagesAsync(id, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<ApplicationImageDto>>.Success(images));
    }

    /// <summary>Uploads an image for an insurance application.</summary>
    [HttpPost("{id:guid}/images")]
    public async Task<ActionResult<ApiResponse<ApplicationImageDto>>> UploadImage(
        Guid id,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new UnsupportedImageFormatException(
                "No file was uploaded. Send a non-empty file in the multipart/form-data field 'file'.");
        }

        using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream, cancellationToken);
        var image = await applicationImageService.UploadImageAsync(
            id,
            new UploadApplicationImageRequest
            {
                FileName = Path.GetFileName(file.FileName),
                Content = memoryStream.ToArray()
            },
            User.GetUserId(),
            cancellationToken);
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<ApplicationImageDto>.Success(image));
    }
}
