using System.Collections.Immutable;
using SnackQuest.Data;
using SnackQuest.Models;

namespace SnackQuest.Services;

/// <summary>
/// Stateless service providing immutable snack filtering, category counts, and repeat-aware random picks.
/// </summary>
public sealed class SnackService : ISnackService
{
    private readonly ImmutableArray<Snack> _items;
    private readonly CategoryCounts _counts;
    private readonly Func<int, int> _randomIndexProvider;

    public SnackService(
        ImmutableArray<Snack>? items = null,
        Func<int, int>? randomIndexProvider = null)
    {
        _items = items ?? SnackCatalog.Items;
        _randomIndexProvider = randomIndexProvider ?? (max => Random.Shared.Next(max));
        _counts = new CategoryCounts(
            All: _items.Length,
            Savory: _items.Count(s => s.Category == SnackCategory.Savory),
            Sweet: _items.Count(s => s.Category == SnackCategory.Sweet),
            Drinks: _items.Count(s => s.Category == SnackCategory.Drinks));
    }

    public SnackListResponse GetSnacks(string? category)
    {
        var normalized = NormalizeOrThrow(category);
        var filtered = FilterByCategory(normalized);

        return new SnackListResponse(normalized, _counts, filtered);
    }

    public SurpriseResponse GetSurprise(string? category, string? excludeId = null)
    {
        var normalized = NormalizeOrThrow(category);
        var activePool = FilterByCategory(normalized);

        if (activePool.Length == 0)
        {
            throw new InvalidOperationException($"No snacks available for category '{normalized}'.");
        }

        var trimmedExclude = string.IsNullOrWhiteSpace(excludeId) ? null : excludeId.Trim();
        var candidates = trimmedExclude is null
            ? activePool
            : activePool.Where(s => !string.Equals(s.Id, trimmedExclude, StringComparison.OrdinalIgnoreCase)).ToImmutableArray();

        // Fall back to the full active pool if excluding would leave no choices (e.g., single-item pool).
        var pool = candidates.Length > 0 ? candidates : activePool;
        var index = _randomIndexProvider(pool.Length);

        return new SurpriseResponse(normalized, pool[index]);
    }

    private static string NormalizeOrThrow(string? rawCategory)
    {
        if (!SnackCategory.TryNormalize(rawCategory, out var normalized))
        {
            throw new ArgumentException(
                $"Invalid category '{rawCategory}'. Allowed values: {SnackCategory.AllowedValues}.",
                nameof(rawCategory));
        }

        return normalized;
    }

    private ImmutableArray<Snack> FilterByCategory(string normalizedCategory) =>
        normalizedCategory == SnackCategory.All
            ? _items
            : _items.Where(s => s.Category == normalizedCategory).ToImmutableArray();
}
