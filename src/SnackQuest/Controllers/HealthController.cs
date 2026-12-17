using Microsoft.AspNetCore.Mvc;

namespace SnackQuest.Controllers;

/// <summary>
/// Lightweight liveness probe used locally and after Azure deployment.
/// </summary>
[ApiController]
[Route("health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult GetHealth() => Ok(new { status = "ok" });
}
