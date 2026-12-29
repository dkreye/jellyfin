using System;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;

namespace MediaBrowser.Controller.Library;

/// <summary>
/// The mark of a title the user took out of "Continue Watching": the time it was hidden, stored with the display
/// preferences. The title stays hidden until it is played again; its resume position is kept.
/// </summary>
public static class HiddenFromResume
{
    /// <summary>
    /// The client name the mark is stored under.
    /// </summary>
    public const string Client = "HideFromResume";

    /// <summary>
    /// The key of the time in ticks.
    /// </summary>
    public const string Key = "HiddenAt";

    /// <summary>
    /// Gets the id of the item that carries the mark: the series for an episode, the primary version for any other.
    /// </summary>
    /// <param name="item">The item to hide.</param>
    /// <returns>The id.</returns>
    public static Guid GetMarkedId(BaseItem item)
        => item switch
        {
            Episode { SeriesId: var seriesId } when seriesId != Guid.Empty => seriesId,
            Video { PrimaryVersionId: { } primaryId } => primaryId,
            _ => item.Id
        };
}
