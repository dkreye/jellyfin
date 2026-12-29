using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Jellyfin.Database.Implementations;
using MediaBrowser.Controller.Library;
using Microsoft.EntityFrameworkCore;

namespace Jellyfin.Server.Implementations.Item;

/// <summary>
/// Reads the marks of <see cref="HiddenFromResume"/>.
/// </summary>
internal static class HiddenFromResumeQuery
{
    /// <summary>
    /// Gets the started items that were not played since the user hid them or their series.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="userId">The user id.</param>
    /// <returns>The ids of the items, each version on its own.</returns>
    public static Guid[] GetItemIds(JellyfinDbContext context, Guid userId)
    {
        var marks = GetMarks(context, userId);
        if (marks.Count == 0)
        {
            return [];
        }

        var hiddenAt = marks.ToDictionary(m => m.ItemId, m => m.HiddenAt);
        var seriesHiddenAt = GetSeriesKeys(marks);

        return context.UserData
            .AsNoTracking()
            .Where(ud => ud.UserId == userId && ud.PlaybackPositionTicks > 0)
            .Join(
                context.BaseItems,
                ud => ud.ItemId,
                e => e.Id,
                (ud, e) => new { e.Id, e.PrimaryVersionId, e.SeriesPresentationUniqueKey, ud.LastPlayedDate })
            .ToList()
            .GroupBy(e => e.Id)
            .Where(g =>
            {
                var item = g.First();
                var hidden = Math.Max(
                    hiddenAt.GetValueOrDefault(item.PrimaryVersionId ?? item.Id),
                    seriesHiddenAt.GetValueOrDefault(item.SeriesPresentationUniqueKey ?? string.Empty));
                return hidden > 0 && g.All(e => IsHidden(e.LastPlayedDate, hidden));
            })
            .Select(g => g.Key)
            .ToArray();
    }

    /// <summary>
    /// Gets when the user hid series.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="userId">The user id.</param>
    /// <returns>The time in ticks by presentation key of the series.</returns>
    public static Dictionary<string, long> GetSeriesKeys(JellyfinDbContext context, Guid userId)
        => GetSeriesKeys(GetMarks(context, userId));

    /// <summary>
    /// Checks whether a mark still counts.
    /// </summary>
    /// <param name="lastPlayedDate">When the title was last played.</param>
    /// <param name="hiddenAt">When it was hidden, in ticks.</param>
    /// <returns><c>true</c> if it was not played since.</returns>
    public static bool IsHidden(DateTime? lastPlayedDate, long hiddenAt)
        => (lastPlayedDate?.Ticks ?? 0) <= hiddenAt;

    private static Dictionary<string, long> GetSeriesKeys(List<(Guid ItemId, string? Key, long HiddenAt)> marks)
        => marks
            .Where(m => !string.IsNullOrEmpty(m.Key))
            .GroupBy(m => m.Key!)
            .ToDictionary(g => g.Key, g => g.Max(m => m.HiddenAt));

    private static List<(Guid ItemId, string? Key, long HiddenAt)> GetMarks(JellyfinDbContext context, Guid userId)
        => context.CustomItemDisplayPreferences
            .AsNoTracking()
            .Where(p => p.UserId == userId && p.Client == HiddenFromResume.Client && p.Key == HiddenFromResume.Key)
            .Join(context.BaseItems, p => p.ItemId, e => e.Id, (p, e) => new { e.Id, e.PresentationUniqueKey, p.Value })
            .ToList()
            .Select(m => (
                m.Id,
                m.PresentationUniqueKey,
                long.TryParse(m.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) ? ticks : 0))
            .ToList();
}
