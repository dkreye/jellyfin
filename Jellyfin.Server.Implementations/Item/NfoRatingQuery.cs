#pragma warning disable RS0030 // Do not use banned APIs

using System;
using System.Linq.Expressions;
using Jellyfin.Database.Implementations.Entities;
using MediaBrowser.Model.Dto;

namespace Jellyfin.Server.Implementations.Item;

/// <summary>
/// Finds the "userrating" of the NFO within the serialized data of an item. It has no column of its own, as that would
/// need a change of the database that the official server does not know.
/// </summary>
public static class NfoRatingQuery
{
    // An "ItemRating" as it is serialized. Quotation marks within a text are escaped, so it cannot be part of one
    private const string Marker = "\"Source\":\"" + ItemRating.NfoSource + "\",\"Value\":";

    // The database reads the number at the beginning of a text and ignores the rest. Only a cast by way of "object" is
    // translated for it, "Convert.ToDouble" is not
    private const int NumberLength = 6;

    /// <summary>
    /// Gets the rating, null if there is none.
    /// </summary>
    public static Expression<Func<BaseItemEntity, object?>> Value { get; }
        = e => e.Data!.Contains(Marker)
            ? (double?)(object)e.Data!.Substring(e.Data!.IndexOf(Marker) + Marker.Length, NumberLength)
            : null;

    /// <summary>
    /// Creates a filter for items with a rating in the range.
    /// </summary>
    /// <param name="min">The lowest rating.</param>
    /// <param name="max">The highest rating.</param>
    /// <returns>The filter.</returns>
    public static Expression<Func<BaseItemEntity, bool>> IsBetween(double min, double max)
        => e => e.Data!.Contains(Marker)
            && (double)(object)e.Data!.Substring(e.Data!.IndexOf(Marker) + Marker.Length, NumberLength) >= min
            && (double)(object)e.Data!.Substring(e.Data!.IndexOf(Marker) + Marker.Length, NumberLength) <= max;
}
