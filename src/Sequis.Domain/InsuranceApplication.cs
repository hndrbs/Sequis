namespace Sequis.Domain;

public class InsuranceApplication
{
    public Guid Id { get; set; }
    public required string ApplicationNumber { get; set; }
    public required string CustomerName { get; set; }
    public required string ProductCode { get; set; }
    public decimal Premium { get; set; }
    public ApplicationStatus Status { get; set; }
    public bool IsDeleted { get; set; }
    public Guid CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

}

public enum ApplicationStatus
{
    Submitted,
    Underwriting,
    Approved,
    Rejected
}