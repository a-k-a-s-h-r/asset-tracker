using AssetTracker.Api.Contracts;
using AssetTracker.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AssetTracker.Api.Controllers;

[ApiController]
[Route("assets")]
public class AssetsController : ControllerBase
{
    private readonly AssetService _service;

    public AssetsController(AssetService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<AssetResponse>>> GetAssets([FromQuery] AssetQuery query)
    {
        return Ok(await _service.GetAssetsAsync(query));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AssetResponse>> GetAsset(int id)
    {
        var asset = await _service.GetAssetAsync(id);
        return asset is null ? NotFound() : Ok(asset);
    }

    [HttpPost]
    public async Task<ActionResult<AssetResponse>> CreateAsset(SaveAssetRequest request)
    {
        try
        {
            var created = await _service.CreateAsync(request);
            return CreatedAtAction(nameof(GetAsset), new { id = created.Id }, created);
        }
        catch (DuplicateAssetCodeException ex)
        {
            return DuplicateCodeConflict(ex);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<AssetResponse>> UpdateAsset(int id, SaveAssetRequest request)
    {
        try
        {
            var updated = await _service.UpdateAsync(id, request);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (DuplicateAssetCodeException ex)
        {
            return DuplicateCodeConflict(ex);
        }
    }

    [HttpGet("{id:int}/audit")]
    public async Task<ActionResult<List<AuditLogResponse>>> GetAudit(int id)
    {
        var history = await _service.GetAuditAsync(id);
        return history is null ? NotFound() : Ok(history);
    }

    private ActionResult DuplicateCodeConflict(DuplicateAssetCodeException ex)
    {
        ModelState.AddModelError(nameof(SaveAssetRequest.AssetCode), ex.Message);
        return ValidationProblem(statusCode: StatusCodes.Status409Conflict);
    }
}
