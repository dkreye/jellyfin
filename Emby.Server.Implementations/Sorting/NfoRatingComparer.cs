using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Sorting;

namespace Emby.Server.Implementations.Sorting
{
    /// <summary>
    /// Compares items by the "userrating" of their NFO, unrated items first.
    /// </summary>
    public class NfoRatingComparer : IBaseItemComparer
    {
        /// <inheritdoc />
        public ItemSortBy Type => ItemSortBy.NfoRating;

        /// <inheritdoc />
        public int Compare(BaseItem? x, BaseItem? y)
            => (x?.NfoRating ?? 0).CompareTo(y?.NfoRating ?? 0);
    }
}
