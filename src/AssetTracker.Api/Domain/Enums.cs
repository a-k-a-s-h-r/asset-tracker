namespace AssetTracker.Api.Domain;

public enum AssetCategory
{
    Display,
    Network,
    Compute,
    Sensor
}

public enum AssetLocation
{
    Toronto,
    Vancouver,
    Montreal,
    Calgary
}

public enum AssetStatus
{
    Active,
    Maintenance,
    InActive
}

public enum AuditAction
{
    CREATED,
    UPDATED
}
