namespace SnackQuest.Models;

/// <summary>
/// Canonical category identifiers and input normalization for snack queries.
/// </summary>
public static class SnackCategory
{
    public const string All = "all";
    public const string Savory = "savory";
    public const string Sweet = "sweet";
    public const string Drinks = "drinks";

    public const string AllowedValues = "all, savory, sweet, drinks";

    private static readonly HashSet<string> ValidSet = new(StringComparer.Ordinal)
    {
        All,
        Savory,
        Sweet,
        Drinks
    };

    /// <summary>
    /// Normalizes a raw category query value; blank or whitespace defaults to <see cref="All"/>.
    /// </summary>
    public static bool TryNormalize(string? raw, out string normalized)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            normalized = All;
            return true;
        }

        var candidate = raw.Trim().ToLowerInvariant();
        if (ValidSet.Contains(candidate))
        {
            normalized = candidate;
            return true;
        }

        normalized = string.Empty;
        return false;
    }
}
