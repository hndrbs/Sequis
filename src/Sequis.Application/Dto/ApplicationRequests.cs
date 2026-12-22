namespace Sequis.Application.Dto;

public sealed record CreateInsuranceApplicationRequest
{
    public string ApplicationNumber { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string ProductCode { get; init; } = string.Empty;
    public decimal Premium { get; init; }
}
