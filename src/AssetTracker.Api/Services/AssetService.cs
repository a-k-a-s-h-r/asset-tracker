using System.Linq.Expressions;
using System.Text.Json;
using AssetTracker.Api.Contracts;
using AssetTracker.Api.Data;
using AssetTracker.Api.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AssetTracker.Api.Services;

public class AssetService
{
    private const string LikeEscape = "\\";

    private static readonly Expression<Func<Asset, AssetResponse>> ToResponse = a => new AssetResponse(
        a.Id,
        a.AssetCode,
        a.Name,
        a.Category,
        a.Location,
        a.Status,
        a.CreatedAt,
        a.UpdatedAt);

    private static readonly Func<Asset, AssetResponse> ToResponseNow = ToResponse.Compile();

    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _clock;

    public AssetService(AppDbContext db, ICurrentUser currentUser, TimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<PagedResult<AssetResponse>> GetAssetsAsync(AssetQuery query)
    {
        var assets = _db.Assets.AsNoTracking().AsQueryable();

        if (query.Category.HasValue)
        {
            assets = assets.Where(a => a.Category == query.Category.Value);
        }

        if (query.Location.HasValue)
        {
            assets = assets.Where(a => a.Location == query.Location.Value);
        }

        if (query.Status.HasValue)
        {
            assets = assets.Where(a => a.Status == query.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{EscapeLike(query.Search.Trim())}%";
            assets = assets.Where(a =>
                EF.Functions.Like(a.Name, pattern, LikeEscape) ||
                EF.Functions.Like(a.AssetCode, pattern, LikeEscape));
        }

        var totalCount = await assets.CountAsync();

        var items = await assets
            .OrderBy(a => a.AssetCode)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(ToResponse)
            .ToListAsync();

        return new PagedResult<AssetResponse>(items, totalCount, query.Page, query.PageSize);
    }

    public async Task<AssetResponse?> GetAssetAsync(int id)
    {
        return await _db.Assets
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(ToResponse)
            .FirstOrDefaultAsync();
    }

    public async Task<AssetResponse> CreateAsync(SaveAssetRequest request)
    {
        var assetCode = request.AssetCode!;

        if (await _db.Assets.AnyAsync(a => a.AssetCode == assetCode))
        {
            throw new DuplicateAssetCodeException(assetCode);
        }

        var now = _clock.GetUtcNow().UtcDateTime;

        var asset = new Asset
        {
            AssetCode = assetCode,
            Name = request.Name!,
            Category = request.Category!.Value,
            Location = request.Location!.Value,
            Status = request.Status!.Value,
            CreatedAt = now,
            UpdatedAt = now
        };

        asset.AuditLogs.Add(new AuditLog
        {
            Action = AuditAction.CREATED,
            ChangedBy = _currentUser.Name,
            Changes = AuditDiff.ForCreated(asset),
            Timestamp = now
        });

        _db.Assets.Add(asset);

        await SaveOrThrowDuplicateAsync(assetCode);

        return ToResponseNow(asset);
    }

    public async Task<AssetResponse?> UpdateAsync(int id, SaveAssetRequest request)
    {
        var asset = await _db.Assets.FirstOrDefaultAsync(a => a.Id == id);

        if (asset is null)
        {
            return null;
        }

        var assetCode = request.AssetCode!;

        if (await _db.Assets.AnyAsync(a => a.AssetCode == assetCode && a.Id != id))
        {
            throw new DuplicateAssetCodeException(assetCode);
        }

        var before = AuditDiff.Snapshot(asset);

        asset.AssetCode = assetCode;
        asset.Name = request.Name!;
        asset.Category = request.Category!.Value;
        asset.Location = request.Location!.Value;
        asset.Status = request.Status!.Value;

        var changes = AuditDiff.ForUpdated(before, AuditDiff.Snapshot(asset));

        if (changes is null)
        {
            return ToResponseNow(asset);
        }

        var now = _clock.GetUtcNow().UtcDateTime;
        asset.UpdatedAt = now;

        asset.AuditLogs.Add(new AuditLog
        {
            Action = AuditAction.UPDATED,
            ChangedBy = _currentUser.Name,
            Changes = changes,
            Timestamp = now
        });

        await SaveOrThrowDuplicateAsync(assetCode);

        return ToResponseNow(asset);
    }

    public async Task<List<AuditLogResponse>?> GetAuditAsync(int assetId)
    {
        if (!await _db.Assets.AnyAsync(a => a.Id == assetId))
        {
            return null;
        }

        var logs = await _db.AuditLogs
            .AsNoTracking()
            .Where(l => l.AssetId == assetId)
            .OrderBy(l => l.Timestamp)
            .ThenBy(l => l.Id)
            .ToListAsync();

        return logs
            .Select(l => new AuditLogResponse(
                l.Id,
                l.AssetId,
                l.Action,
                l.ChangedBy,
                JsonSerializer.Deserialize<JsonElement>(l.Changes),
                l.Timestamp))
            .ToList();
    }

    private async Task SaveOrThrowDuplicateAsync(string assetCode)
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsDuplicateAssetCode(ex))
        {
            throw new DuplicateAssetCodeException(assetCode);
        }
    }

    private static bool IsDuplicateAssetCode(DbUpdateException ex)
    {
        return ex.InnerException is SqliteException { SqliteErrorCode: 19 } sqlite
            && sqlite.Message.Contains("asset_code");
    }

    private static string EscapeLike(string text)
    {
        return text
            .Replace(LikeEscape, LikeEscape + LikeEscape)
            .Replace("%", LikeEscape + "%")
            .Replace("_", LikeEscape + "_");
    }
}
