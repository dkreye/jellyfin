using System;
using System.Collections.Generic;
using System.Linq;

namespace MediaBrowser.Model.Dto;

/// <summary>
/// One attributed score of an item, on a 0-10 scale whatever the scale of its source.
/// </summary>
public class ItemRating
{
    /// <summary>
    /// The source of the "userrating" of an NFO file: the library owner's score, the same for every user.
    /// </summary>
    public const string NfoSource = "nfo";

    /// <summary>
    /// Gets or sets the source, e.g. "imdb", "rottenTomatoesCritic" or "nfo".
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the score, 0-10.
    /// </summary>
    public double Value { get; set; }

    /// <summary>
    /// Gets or sets the number of votes, if known.
    /// </summary>
    public int? Votes { get; set; }

    /// <summary>
    /// Merges two lists of ratings, one rating per source.
    /// </summary>
    /// <param name="preferred">The ratings that win.</param>
    /// <param name="others">The ratings used for the remaining sources.</param>
    /// <returns>The merged list, or null when there are none.</returns>
    public static IReadOnlyList<ItemRating>? Merge(IEnumerable<ItemRating>? preferred, IEnumerable<ItemRating>? others)
    {
        var merged = (preferred ?? [])
            .Concat(others ?? [])
            .DistinctBy(i => i.Source, StringComparer.Ordinal)
            .ToArray();
        return merged.Length == 0 ? null : merged;
    }
}
