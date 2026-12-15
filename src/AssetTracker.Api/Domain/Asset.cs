namespace AssetTracker.Api.Domain;

public class Asset
{
    public int Id { get; set; }

    public string AssetCode { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public AssetCategory Category { get; set; }

    public AssetLocation Location { get; set; }

    public AssetStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public List<AuditLog> AuditLogs { get; set; } = new();
}
