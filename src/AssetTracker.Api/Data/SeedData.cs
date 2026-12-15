using AssetTracker.Api.Domain;
using AssetTracker.Api.Services;

namespace AssetTracker.Api.Data;

public static class SeedData
{
    private const int AssetCount = 42;

    private static readonly Dictionary<AssetCategory, string[]> Names = new()
    {
        [AssetCategory.Display] = ["Conference Room Display", "Lobby Video Wall", "Reception Monitor"],
        [AssetCategory.Network] = ["Core Switch", "Edge Router", "Wireless Access Point"],
        [AssetCategory.Compute] = ["Application Server", "Database Server", "Build Server"],
        [AssetCategory.Sensor] = ["Temperature Sensor", "Humidity Sensor", "Motion Sensor"]
    };

    public static void Initialize(AppDbContext db)
    {
        if (db.Assets.Any())
        {
            return;
        }

        var categories = Enum.GetValues<AssetCategory>();
        var locations = Enum.GetValues<AssetLocation>();
        var now = DateTime.UtcNow;

        for (var i = 0; i < AssetCount; i++)
        {
            var category = categories[i % categories.Length];
            var createdAt = now.AddDays(-(AssetCount - i));

            var asset = new Asset
            {
                AssetCode = $"AST-{1001 + i}",
                Name = $"{Names[category][(i / 4) % 3]} {i + 1}",
                Category = category,
                Location = locations[(i / 4) % locations.Length],
                Status = PickStatus(i),
                CreatedAt = createdAt,
                UpdatedAt = createdAt
            };

            asset.AuditLogs.Add(new AuditLog
            {
                Action = AuditAction.CREATED,
                ChangedBy = "seed",
                Changes = AuditDiff.ForCreated(asset),
                Timestamp = createdAt
            });

            db.Assets.Add(asset);
        }

        db.SaveChanges();
    }

    private static AssetStatus PickStatus(int index)
    {
        if (index % 7 == 0) return AssetStatus.InActive;
        if (index % 5 == 0) return AssetStatus.Maintenance;
        return AssetStatus.Active;
    }
}
