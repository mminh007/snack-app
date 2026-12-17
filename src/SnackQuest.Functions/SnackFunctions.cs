using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using SnackQuest.Services;

namespace SnackQuest.Functions;

/// <summary>
/// Read-only HTTP GET Azure Functions (dotnet-isolated:10.0) for Azure Static Web Apps Free hosting.
/// </summary>
public sealed class SnackFunctions
{
    private readonly ISnackService _snackService;

    public SnackFunctions(ISnackService snackService)
    {
        _snackService = snackService;
    }

    [Function("GetSnacks")]
    public IActionResult GetSnacks(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "snacks")] HttpRequest req)
    {
        try
        {
            string? category = req.Query["category"];
            return new OkObjectResult(_snackService.GetSnacks(category));
        }
        catch (ArgumentException ex)
        {
            return new BadRequestObjectResult(new { error = ex.Message });
        }
    }

    [Function("GetSurprise")]
    public IActionResult GetSurprise(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "snacks/surprise")] HttpRequest req)
    {
        try
        {
            string? category = req.Query["category"];
            string? excludeId = req.Query["excludeId"];
            return new OkObjectResult(_snackService.GetSurprise(category, excludeId));
        }
        catch (ArgumentException ex)
        {
            return new BadRequestObjectResult(new { error = ex.Message });
        }
    }

    [Function("GetHealth")]
    public IActionResult GetHealth(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "health")] HttpRequest req) =>
        new OkObjectResult(new { status = "ok" });
}
