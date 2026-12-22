namespace Sequis.Application.Dto;

public sealed record InsuranceApplicationDto(
    Guid Id,
    string ApplicationNumber,
    string CustomerName,
    string ProductCode,
    decimal Premium,
    string Status,
    DateTimeOffset CreatedAt);
