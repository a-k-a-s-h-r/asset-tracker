using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using AssetTracker.Api.Domain;

namespace AssetTracker.Api.Contracts;

public class AssetQuery
{
    public AssetCategory? Category { get; set; }

    public AssetLocation? Location { get; set; }

    public AssetStatus? Status { get; set; }

    public string? Search { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Page must be 1 or greater.")]
    public int Page { get; set; } = 1;

    [Range(1, 50, ErrorMessage = "Page size must be between 1 and 50.")]
    public int PageSize { get; set; } = 10;
}

public class SaveAssetRequest
{
    private string? _assetCode;
    private string? _name;

    [Required(ErrorMessage = "Asset code is required.")]
    [RegularExpression(@"^AST-\d{4}$", ErrorMessage = "Asset code must look like AST-1001.")]
    public string? AssetCode
    {
        get => _assetCode;
        set => _assetCode = value?.Trim().ToUpperInvariant();
    }

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be 2 to 100 characters.")]
    public string? Name
    {
        get => _name;
        set => _name = value?.Trim();
    }

    [Required(ErrorMessage = "Category is required.")]
    public AssetCategory? Category { get; set; }

    [Required(ErrorMessage = "Location is required.")]
    public AssetLocation? Location { get; set; }

    [Required(ErrorMessage = "Status is required.")]
    public AssetStatus? Status { get; set; }
}

public record AssetResponse(
    int Id,
    string AssetCode,
    string Name,
    AssetCategory Category,
    AssetLocation Location,
    AssetStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record AuditLogResponse(
    int Id,
    int AssetId,
    AuditAction Action,
    string ChangedBy,
    JsonElement Changes,
    DateTime Timestamp);

public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => (TotalCount + PageSize - 1) / PageSize;
}

public record Lookups(string[] Categories, string[] Locations, string[] Statuses);
