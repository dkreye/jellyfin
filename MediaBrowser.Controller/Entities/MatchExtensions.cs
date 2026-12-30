using System;
using System.Collections.Generic;
using System.Linq;
using MediaBrowser.Model.Entities;

namespace MediaBrowser.Controller.Entities;

/// <summary>
/// Tells which online databases have an item. That of its collection does not count.
/// </summary>
public static class MatchExtensions
{
    /// <summary>
    /// Checks whether an item has an id of an online database.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether the item has a match.</returns>
    public static bool HasMatch(this BaseItem item)
        => item.GetMatches().Any();

    /// <summary>
    /// Gets the online databases an item has an id of.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The names of the databases.</returns>
    public static IEnumerable<string> GetMatches(this BaseItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return item.ProviderIds
            .Where(i => !string.IsNullOrEmpty(i.Value) && !string.Equals(i.Key, nameof(MetadataProvider.TmdbCollection), StringComparison.OrdinalIgnoreCase))
            .Select(i => i.Key);
    }
}
