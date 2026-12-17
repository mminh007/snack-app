using SnackQuest.Models;

namespace SnackQuest.Services;

/// <summary>
/// Read-only query and random surprise selection service over immutable snacks.
/// </summary>
public interface ISnackService
{
    SnackListResponse GetSnacks(string? category);

    SurpriseResponse GetSurprise(string? category, string? excludeId = null);
}
