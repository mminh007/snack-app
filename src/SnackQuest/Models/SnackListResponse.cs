namespace SnackQuest.Models;

/// <summary>
/// Response payload returned by <c>GET /api/snacks</c>.
/// </summary>
public sealed record SnackListResponse(
    string ActiveCategory,
    CategoryCounts Counts,
    IReadOnlyList<Snack> Items);
