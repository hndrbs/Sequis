namespace Sequis.Domain;

public class InsuranceApplication
{
    public Guid Id { get; set; }
    public required string ApplicationNumber { get; set; }
    public required string CustomerName { get; set; }
    public required string ProductCode { get; set; }
    public decimal Premium { get; set; }
    public ApplicationStatus Status { get; private set; } = ApplicationStatus.Submitted;
    public bool IsDeleted { get; set; }
    public Guid CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public void ChangeStatus(ApplicationStatus nextStatus)
    {
        if (nextStatus == Status)
        {
            return;
        }

        if (!CanTransitionTo(nextStatus))
        {
            throw new InvalidApplicationStatusTransitionException(Status, nextStatus);
        }

        Status = nextStatus;
    }

    private bool CanTransitionTo(ApplicationStatus nextStatus) => (Status, nextStatus) switch
    {
        (ApplicationStatus.Submitted, ApplicationStatus.Underwriting) => true,
        (ApplicationStatus.Underwriting, ApplicationStatus.Approved) => true,
        (ApplicationStatus.Underwriting, ApplicationStatus.Rejected) => true,
        _ => false
    };
}

public enum ApplicationStatus
{
    Submitted,
    Underwriting,
    Approved,
    Rejected
}

public sealed class InvalidApplicationStatusTransitionException(
    ApplicationStatus currentStatus,
    ApplicationStatus nextStatus)
    : Exception($"Cannot change application status from '{currentStatus}' to '{nextStatus}'.");