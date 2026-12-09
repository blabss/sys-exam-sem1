using RecommendationService.Data;
using Microsoft.AspNetCore.Mvc;

namespace RecommendationService.Controllers;

[ApiController]
[Route("recommendations")]
public class RecommendationsController(ProductStore products) : ControllerBase
{
    private static int received;
    private static int delayMs;

    [HttpGet]
    public async Task<ActionResult<string[]>> Get(CancellationToken cancellation)
    {
        Interlocked.Increment(ref received);
        await Task.Delay(Volatile.Read(ref delayMs), cancellation);
        return Ok(products.GetNames());
    }

    // Local experiment controls; these routes are not part of checkout.
    [HttpGet("/demo/count")]
    public int Count() => Volatile.Read(ref received);

    [HttpPut("/demo/slow/{enabled:bool}")]
    public IActionResult SetSlow(bool enabled)
    {
        Volatile.Write(ref delayMs, enabled ? 600 : 0);
        return NoContent();
    }
}
