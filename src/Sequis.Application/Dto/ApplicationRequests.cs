using Sequis.Domain;

namespace Sequis.Application.Dto;

public sealed record CreateInsuranceApplicationRequest
{
    public string ApplicationNumber { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string ProductCode { get; init; } = string.Empty;
    public decimal Premium { get; init; }
}

public sealed record UpdateInsuranceApplicationRequest
{
    public string ApplicationNumber { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string ProductCode { get; init; } = string.Empty;
    public decimal Premium { get; init; }
    public ApplicationStatus? Status { get; init; }
}

public sealed record UploadApplicationImageRequest
{
    public required string FileName { get; init; }
    public required byte[] Content { get; init; }
}

public sealed class GetInsuranceApplicationsQuery : PagedQuery
{
    public ApplicationStatus? Status { get; set; }
    public ApplicationSort Sort { get; set; } = ApplicationSort.CreatedAtDesc;
}

public enum ApplicationSort
{
    CreatedAtAsc,
    CreatedAtDesc
}
