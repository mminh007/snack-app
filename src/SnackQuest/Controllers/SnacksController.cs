using Microsoft.AspNetCore.Mvc;
using SnackQuest.Models;
using SnackQuest.Services;

namespace SnackQuest.Controllers;

/// <summary>
/// Read-only HTTP GET endpoints for browsing and picking snacks.
/// </summary>
[ApiController]
[Route("api/snacks")]
public sealed class SnacksController : ControllerBase
{
    private readonly ISnackService _snackService;

    public SnacksController(ISnackService snackService)
    {
        _snackService = snackService;
    }

    /// <summary>
    /// Returns snacks filtered by optional category along with immutable category counts.
    /// </summary>
    [HttpGet]
    public ActionResult<SnackListResponse> GetSnacks([FromQuery] string? category = null)
    {
        try
        {
            return Ok(_snackService.GetSnacks(category));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Randomly selects a snack from the active category, avoiding <paramref name="excludeId"/> when possible.
    /// </summary>
    [HttpGet("surprise")]
    public ActionResult<SurpriseResponse> GetSurprise(
        [FromQuery] string? category = null,
        [FromQuery] string? excludeId = null)
    {
        try
        {
            return Ok(_snackService.GetSurprise(category, excludeId));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
