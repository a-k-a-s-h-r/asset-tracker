using AssetTracker.Api.Contracts;
using AssetTracker.Api.Domain;
using Microsoft.AspNetCore.Mvc;

namespace AssetTracker.Api.Controllers;

[ApiController]
[Route("lookups")]
public class LookupsController : ControllerBase
{
    [HttpGet]
    public ActionResult<Lookups> GetLookups()
    {
        return Ok(new Lookups(
            Enum.GetNames<AssetCategory>(),
            Enum.GetNames<AssetLocation>(),
            Enum.GetNames<AssetStatus>()));
    }
}
