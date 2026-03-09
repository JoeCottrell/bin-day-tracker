using BinDay.Api.Models;
using BinDay.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace BinDay.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BinController(BinCollectionService binService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(BinCollectionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BinCollectionResult), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetBinCollections(
        [FromQuery] string postcode,
        [FromQuery] string houseNumber)
    {
        if (string.IsNullOrWhiteSpace(postcode))
            return BadRequest(new BinCollectionResult(false, "Postcode is required.", null));

        if (string.IsNullOrWhiteSpace(houseNumber))
            return BadRequest(new BinCollectionResult(false, "House number is required.", null));

        var result = await binService.GetCollectionsAsync(postcode, houseNumber);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
