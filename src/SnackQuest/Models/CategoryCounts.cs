namespace SnackQuest.Models;

/// <summary>
/// Immutable item counts across every category tab.
/// </summary>
public sealed record CategoryCounts(
    int All,
    int Savory,
    int Sweet,
    int Drinks);
