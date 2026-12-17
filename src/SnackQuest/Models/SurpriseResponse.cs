namespace SnackQuest.Models;

/// <summary>
/// Response payload returned by <c>GET /api/snacks/surprise</c>.
/// </summary>
public sealed record SurpriseResponse(
    string ActiveCategory,
    Snack Snack);
