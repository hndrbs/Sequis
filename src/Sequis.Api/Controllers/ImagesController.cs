using Microsoft.AspNetCore.Mvc;
using Sequis.Application.Interfaces;

namespace Sequis.Api.Controllers;

/// <summary>Handles application image retrieval requests.</summary>
[ApiController]
[Route("api/images")]
public sealed class ImagesController(IApplicationImageService applicationImageService) : ControllerBase
{
    /// <summary>Retrieves the original image content.</summary>
    [HttpGet("{imageId:guid}")]
    public async Task<IActionResult> GetContent(
        Guid imageId,
        CancellationToken cancellationToken)
    {
        var image = await applicationImageService.GetImageAsync(imageId, cancellationToken);
        return File(image.Content, image.ContentType);
    }

    /// <summary>Deletes an application image.</summary>
    [HttpDelete("{imageId:guid}")]
    public async Task<IActionResult> Delete(
        Guid imageId,
        CancellationToken cancellationToken)
    {
        await applicationImageService.DeleteImageAsync(imageId, cancellationToken);
        return NoContent();
    }
}
