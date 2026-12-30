#pragma warning disable CS1591

using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Library;

namespace MediaBrowser.Providers.Manager
{
    public class RefreshResult
    {
        public ItemUpdateType UpdateType { get; set; }

        public string? ErrorMessage { get; set; }

        public int Failures { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether an online database was found to have an item that had no id before, not even in its NFO.
        /// </summary>
        public bool IsNewlyMatched { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether an online database has the item of an NFO, so the NFO may lack something.
        /// </summary>
        public bool CanCompleteNfo { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the NFO has none of the ids of the item, so that everything of that match is wrong.
        /// </summary>
        public bool IsMatchGone { get; set; }

        /// <summary>
        /// Gets or sets the collection an online database has the item in.
        /// </summary>
        public OnlineCollection? OnlineCollection { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the item has an NFO.
        /// </summary>
        public bool HasLocalMetadata { get; set; }
    }
}
