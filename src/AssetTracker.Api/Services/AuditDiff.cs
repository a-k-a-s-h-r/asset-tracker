using System.Text.Json;
using AssetTracker.Api.Domain;

namespace AssetTracker.Api.Services;

public static class AuditDiff
{
    public static Dictionary<string, string> Snapshot(Asset asset) => new()
    {
        ["assetCode"] = asset.AssetCode,
        ["name"] = asset.Name,
        ["category"] = asset.Category.ToString(),
        ["location"] = asset.Location.ToString(),
        ["status"] = asset.Status.ToString()
    };

    public static string ForCreated(Asset asset)
    {
        var changes = Snapshot(asset).ToDictionary(
            field => field.Key,
            field => Change(null, field.Value));

        return JsonSerializer.Serialize(changes);
    }

    public static string? ForUpdated(Dictionary<string, string> before, Dictionary<string, string> after)
    {
        var changes = new Dictionary<string, Dictionary<string, string?>>();

        foreach (var (field, newValue) in after)
        {
            if (before[field] != newValue)
            {
                changes[field] = Change(before[field], newValue);
            }
        }

        return changes.Count == 0 ? null : JsonSerializer.Serialize(changes);
    }

    private static Dictionary<string, string?> Change(string? oldValue, string? newValue) =>
        new() { ["old"] = oldValue, ["new"] = newValue };
}
