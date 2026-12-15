namespace AssetTracker.Api.Domain;

public class AuditLog
{
    public int Id { get; set; }

    public int AssetId { get; set; }

    public Asset Asset { get; set; } = null!;

    public AuditAction Action { get; set; }

    public string ChangedBy { get; set; } = string.Empty;

    public string Changes { get; set; } = "{}";

    public DateTime Timestamp { get; set; }
}
