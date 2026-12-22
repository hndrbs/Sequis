namespace Sequis.Domain;

public class ApplicationImage
{
    public Guid Id { get; set; }
    public required string FileName { get; set; }
    public required string ContentType { get; set; }
    public Guid ApplicationId { get; set; }
    public InsuranceApplication Application { get; set; } = null!;
    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}