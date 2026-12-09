using Microsoft.AspNetCore.Mvc;

namespace RecommendationService.Controllers;

[ApiController]
[Route("recommendations")]
public class RecommendationsController : ControllerBase
{
    [HttpGet]
    public ActionResult<string[]> Get()
    {
        return Ok(new[] { "Kaffebønner", "Kaffefilter" });
    }
}
