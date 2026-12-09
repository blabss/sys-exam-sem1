using CheckoutService.Core;
using Microsoft.AspNetCore.Mvc;
using Polly.Timeout;

namespace CheckoutService.Controllers;

[ApiController]
[Route("checkout")]
public class CheckoutController(RecommendationClient recommendations) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CheckoutPreview>> Get(CancellationToken cancellation)
    {
        try
        {
            return Ok(await recommendations.GetAsync(cancellation));
        }
        catch (TimeoutRejectedException)
        {
            return StatusCode(504);
        }
        catch (HttpRequestException)
        {
            return StatusCode(502);
        }
    }
}
