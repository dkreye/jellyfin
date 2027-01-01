using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Jellyfin.Extensions;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.IO;
using Microsoft.Extensions.Logging;

namespace MediaBrowser.XbmcMetadata.Savers
{
    /// <summary>
    /// Nfo saver for movies.
    /// </summary>
    public class MovieNfoSaver : BaseNfoSaver
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MovieNfoSaver"/> class.
        /// </summary>
        /// <param name="fileSystem">The file system.</param>
        /// <param name="configurationManager">the server configuration manager.</param>
        /// <param name="libraryManager">The library manager.</param>
        /// <param name="userManager">The user manager.</param>
        /// <param name="userDataManager">The user data manager.</param>
        /// <param name="logger">The logger.</param>
        public MovieNfoSaver(
            IFileSystem fileSystem,
            IServerConfigurationManager configurationManager,
            ILibraryManager libraryManager,
            IUserManager userManager,
            IUserDataManager userDataManager,
            ILogger<MovieNfoSaver> logger)
            : base(fileSystem, configurationManager, libraryManager, userManager, userDataManager, logger)
        {
        }

        /// <inheritdoc />
        protected override string GetLocalSavePath(BaseItem item)
            => GetMovieSavePaths(new ItemInfo(item)).FirstOrDefault() ?? Path.ChangeExtension(item.Path, ".nfo");

        /// <inheritdoc />
        protected override IEnumerable<string> GetReadPaths(BaseItem item)
            => GetMovieSavePaths(new ItemInfo(item));

        internal static IEnumerable<string> GetMovieSavePaths(ItemInfo item)
        {
            var path = item.ContainingFolderPath;
            if (item.VideoType == VideoType.Dvd && !item.IsPlaceHolder)
            {
                yield return Path.Combine(path, "VIDEO_TS", "VIDEO_TS.nfo");
            }

            if (!item.IsPlaceHolder && (item.VideoType == VideoType.Dvd || item.VideoType == VideoType.BluRay))
            {
                yield return Path.Combine(path, Path.GetFileName(path) + ".nfo");
            }
            else
            {
                yield return Path.ChangeExtension(item.Path, ".nfo");
            }

            // only allow movie object to read movie.nfo, not owned videos (which will be itemtype video, not movie)
            if (!item.IsInMixedFolder && item.ItemType == typeof(Movie))
            {
                yield return Path.Combine(path, "movie.nfo");
            }
        }

        /// <inheritdoc />
        protected override string GetRootElementName(BaseItem item)
            => item is MusicVideo ? "musicvideo" : "movie";

        /// <inheritdoc />
        public override bool IsEnabledFor(BaseItem item, ItemUpdateType updateType)
        {
            if (!item.SupportsLocalMetadata)
            {
                return false;
            }

            // Check parent for null to avoid running this against things like video backdrops
            // A further part of a video belongs to the NFO of the first one
            if (item is Video video && item is not Episode && !video.ExtraType.HasValue && video.GetStackedVideo() is null)
            {
                return updateType >= MinimumUpdateType;
            }

            return false;
        }

        /// <inheritdoc />
        protected override void WriteCustomElements(BaseItem item, XmlWriter writer)
        {
            if (item.TryGetProviderId(MetadataProvider.Imdb, out var imdb))
            {
                writer.WriteElementString("id", imdb);
            }

            if (item is MusicVideo musicVideo)
            {
                foreach (var artist in musicVideo.Artists.Trimmed().OrderBy(artist => artist))
                {
                    writer.WriteElementString("artist", artist);
                }

                if (!string.IsNullOrEmpty(musicVideo.Album))
                {
                    writer.WriteElementString("album", musicVideo.Album);
                }
            }

            if (item is Movie movie)
            {
                if (!string.IsNullOrEmpty(movie.Edition))
                {
                    writer.WriteElementString("edition", movie.Edition);
                }

                WriteSets(writer, GetCollections(movie));
            }
        }

        /// <inheritdoc />
        protected override IEnumerable<string> GetTagsUsed(BaseItem item)
        {
            foreach (var tag in base.GetTagsUsed(item))
            {
                yield return tag;
            }

            yield return "album";
            yield return "artist";
            yield return "edition";

            // Tags that are not listed are kept as they are in the file
            if (item is not Movie movie || GetCollections(movie).Count > 0)
            {
                yield return "set";
            }

            yield return "id";
        }

        /// <inheritdoc />
        protected override IReadOnlyList<(string Name, string? TmdbId)> GetOnlineCollections(BaseItem item)
            => item is Movie { CollectionNames: not { Length: > 0 } } movie ? GetCollections(movie) : [];

        private IReadOnlyList<(string Name, string? TmdbId)> GetCollections(Movie movie)
            => movie.GetCollectionsForNfo(LibraryManager.GetLibraryOptions(movie).AutomaticallyAddToCollection);
    }
}
