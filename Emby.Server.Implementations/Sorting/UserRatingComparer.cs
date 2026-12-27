#nullable disable

using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Entities;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Sorting;

namespace Emby.Server.Implementations.Sorting
{
    /// <summary>
    /// Compares items by the user's own rating, unrated items first.
    /// </summary>
    public class UserRatingComparer : IUserBaseItemComparer
    {
        /// <inheritdoc />
        public User User { get; set; }

        /// <inheritdoc />
        public ItemSortBy Type => ItemSortBy.UserRating;

        /// <inheritdoc />
        public IUserDataManager UserDataManager { get; set; }

        /// <inheritdoc />
        public IUserManager UserManager { get; set; }

        /// <inheritdoc />
        public int Compare(BaseItem x, BaseItem y)
        {
            return GetValue(x).CompareTo(GetValue(y));
        }

        private double GetValue(BaseItem x)
        {
            return UserDataManager.GetUserData(User, x)?.Rating ?? 0;
        }
    }
}
