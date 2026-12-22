namespace Sequis.Application.Dto;

public sealed record InsuranceApplicationDto(
    Guid Id,
    string ApplicationNumber,
    string CustomerName,
    string ProductCode,
    decimal Premium,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record ApplicationSummaryDto(
    int TotalCount,
    int ApprovedCount,
    int SubmittedCount,
    int RejectedCount);

public sealed record ApplicationImageDto(
    Guid Id,
    Guid ApplicationId,
    string FileName,
    string ContentType,
    long FileSize,
    DateTimeOffset CreatedAt);

public sealed record ApplicationImageContentDto(
    Guid Id,
    Guid ApplicationId,
    string FileName,
    string ContentType,
    byte[] Content);

public sealed record Pagination(
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages,
    string? Status,
    string Sort);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Data,
    Pagination Pagination);
