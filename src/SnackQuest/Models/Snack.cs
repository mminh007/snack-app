namespace SnackQuest.Models;

/// <summary>
/// Immutable snack item served by Snack Quest.
/// </summary>
public sealed record Snack(
    string Id,
    string Name,
    string Category,
    string Tagline,
    string ImageUrl);
