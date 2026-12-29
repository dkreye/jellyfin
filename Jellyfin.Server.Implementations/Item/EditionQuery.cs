#pragma warning disable RS0030 // Do not use banned APIs
#pragma warning disable CA1304, CA1307, CA1310, CA1311, CA1862, CA1866 // The database compares

using System;
using System.Linq;
using System.Linq.Expressions;
using System.Text.Json;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Extensions.Json;
using Jellyfin.Server.Implementations.Extensions;
using MediaBrowser.Controller.Entities;

namespace Jellyfin.Server.Implementations.Item;

/// <summary>
/// Finds the edition of a movie or series within its serialized data, for the same reason as <see cref="NfoRatingQuery"/>.
/// </summary>
public static class EditionQuery
{
    // Quotation marks within a text are escaped, so this cannot be part of one and the next one ends the value
    private const string Marker = "\"" + nameof(IHasEdition.Edition) + "\":\"";

    private const string EmptyValue = Marker + "\"";

    /// <summary>
    /// Creates a filter for items with any edition.
    /// </summary>
    /// <returns>The filter.</returns>
    public static Expression<Func<BaseItemEntity, bool>> HasAny()
        => e => e.Data != null && e.Data.Contains(Marker) && !e.Data.Contains(EmptyValue);

    /// <summary>
    /// Creates a filter for items whose edition contains a text, in upper or lower case.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The filter.</returns>
    public static Expression<Func<BaseItemEntity, bool>> Contains(string text)
    {
        return TextVariants.Get(text)
            .Select(i => JsonSerializer.Serialize(i, JsonDefaults.Options)[1..^1])
            .Select(TextVariants.ToDatabaseLower)
            .Distinct()
            .Select(ContainsSerialized)
            .Or();
    }

    private static Expression<Func<BaseItemEntity, bool>> ContainsSerialized(string text)
        => e => e.Data != null
            && e.Data.Contains(Marker)
            && e.Data.Substring(e.Data.IndexOf(Marker) + Marker.Length)
                .Substring(0, e.Data.Substring(e.Data.IndexOf(Marker) + Marker.Length).IndexOf("\""))
                .ToLower()
                .Contains(text);
}
