#nullable disable

#pragma warning disable CS1591

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;

namespace MediaBrowser.Controller.Entities.Movies
{
    /// <summary>
    /// Class Movie.
    /// </summary>
    public class Movie : Video, IHasSpecialFeatures, IHasTrailers, IHasLookupInfo<MovieInfo>, ISupportsBoxSetGrouping, IHasNfoCollections, IHasEdition
    {
        /// <inheritdoc />
        [JsonIgnore]
        public IReadOnlyList<Guid> SpecialFeatureIds => GetExtras()
            .Where(extra => extra.ExtraType is not null && extra is Video)
            .Select(extra => extra.Id)
            .ToArray();

        /// <inheritdoc />
        [JsonIgnore]
        public IReadOnlyList<BaseItem> LocalTrailers => GetExtras([Model.Entities.ExtraType.Trailer]).ToArray();

        /// <summary>
        /// Gets or sets the name of the TMDb collection.
        /// </summary>
        /// <value>The name of the TMDb collection.</value>
        public string TmdbCollectionName { get; set; }

        [JsonIgnore]
        public string CollectionName
        {
            get => TmdbCollectionName;
            set => TmdbCollectionName = value;
        }

        /// <summary>
        /// Gets or sets all collections named in the NFO. Empty when the only source is <see cref="CollectionName"/>.
        /// </summary>
        /// <value>The names of the collections.</value>
        public string[] CollectionNames { get; set; } = [];

        /// <summary>
        /// Gets or sets the TMDb ids the NFO gives for <see cref="CollectionNames"/>. Null when the NFO was last read by a former version.
        /// </summary>
        /// <value>The TMDb ids by name of the collection.</value>
        public Dictionary<string, string> CollectionTmdbIds { get; set; }

        /// <inheritdoc />
        public string[] FormerCollectionNames { get; set; } = [];

        /// <summary>
        /// Adds a collection named in the NFO.
        /// </summary>
        /// <param name="name">The name of the collection.</param>
        /// <param name="tmdbId">The TMDb id of the collection, if known.</param>
        public void AddCollectionName(string name, string tmdbId = null)
        {
            IHasNfoCollections.Add(this, name, tmdbId);
            if (CollectionNames.Length > 0)
            {
                CollectionName = CollectionNames[0];
            }
        }

        /// <summary>
        /// Gets the names of all collections the movie belongs to: those of the NFO, else the one of TMDb.
        /// </summary>
        /// <returns>The names of the collections.</returns>
        public IReadOnlyList<string> GetCollectionNames()
        {
            if (CollectionNames is { Length: > 0 })
            {
                return CollectionNames;
            }

            return string.IsNullOrEmpty(CollectionName) ? [] : [CollectionName];
        }

        /// <summary>
        /// Gets the collections to write to the NFO, where they count as named by hand from then on.
        /// </summary>
        /// <param name="includeOnline">Whether to write the collection of TMDb if the NFO names none. That of a plugin always is.</param>
        /// <returns>The names of the collections with their TMDb id, null where unknown.</returns>
        public IReadOnlyList<(string Name, string TmdbId)> GetCollectionsForNfo(bool includeOnline)
        {
            if (CollectionNames is { Length: > 0 })
            {
                return IHasNfoCollections.Get(this);
            }

            return OnlineCollection.Get(this) is { } collection && (includeOnline || collection.IsFromPlugin)
                ? [(collection.Name, collection.TmdbId)]
                : [];
        }

        /// <summary>
        /// Takes over the collections of another copy of the movie. Those of one source are never mixed with those of another.
        /// </summary>
        /// <param name="source">The copy to read from.</param>
        /// <param name="replace">Whether to replace existing collections.</param>
        /// <param name="preferNfo">Whether collections named in an NFO replace existing ones.</param>
        public void MergeCollections(Movie source, bool replace, bool preferNfo)
        {
            var names = source.CollectionNames ?? [];
            if (replace
                || string.IsNullOrEmpty(CollectionName)
                || (preferNfo && names.Length > 0))
            {
                CollectionName = source.CollectionName;
                CollectionNames = names;
                CollectionTmdbIds = source.CollectionTmdbIds;
            }
        }

        /// <inheritdoc />
        public string Edition { get; set; }

        /// <summary>
        /// Reads the edition from an "{edition-X}" tag in the file name or, outside of mixed folders, the folder name.
        /// </summary>
        /// <returns>The edition, or null if there is no such tag.</returns>
        public string GetEditionFromPath()
        {
            if (string.IsNullOrEmpty(Path))
            {
                return null;
            }

            return IHasEdition.ReadTag(System.IO.Path.GetFileName(Path))
                ?? (IsInMixedFolder ? null : IHasEdition.ReadTag(System.IO.Path.GetFileName(ContainingFolderPath)));
        }

        /// <summary>
        /// Extras belong to the movie, so all of its editions have them, no matter which one they are stored with.
        /// </summary>
        /// <returns>The ids of all versions of all editions.</returns>
        protected override Guid[] GetExtraOwnerIds()
            => IHasEdition.GetEditions(this, null, new DtoOptions(false))
                .OfType<Movie>()
                .Where(i => !i.Id.Equals(Id))
                .SelectMany(i => i.GetExtraOwnerIdsOfVersions())
                .Concat(GetExtraOwnerIdsOfVersions())
                .Distinct()
                .ToArray();

        private Guid[] GetExtraOwnerIdsOfVersions()
            => base.GetExtraOwnerIds();

        public override double GetDefaultPrimaryImageAspectRatio()
        {
            // hack for tv plugins
            if (SourceType == SourceType.Channel)
            {
                return 0;
            }

            return 2.0 / 3;
        }

        /// <inheritdoc />
        public override UnratedItem GetBlockUnratedType()
        {
            return UnratedItem.Movie;
        }

        public MovieInfo GetLookupInfo()
        {
            var info = GetItemLookupInfo<MovieInfo>();

            if (!IsInMixedFolder)
            {
                var name = System.IO.Path.GetFileName(ContainingFolderPath);

                if (VideoType == VideoType.VideoFile || VideoType == VideoType.Iso)
                {
                    if (string.Equals(name, System.IO.Path.GetFileName(Path), StringComparison.OrdinalIgnoreCase))
                    {
                        // if the folder has the file extension, strip it
                        name = System.IO.Path.GetFileNameWithoutExtension(name);
                    }
                }

                info.Name = name;
            }

            return info;
        }

        internal override ItemUpdateType UpdateFromResolvedItem(BaseItem newItem)
        {
            var updateType = base.UpdateFromResolvedItem(newItem);

            // It was found when the name of the folder still was the title, and neither an NFO nor a match has given it another one
            if (!(NfoTicks > 0)
                && !this.HasMatch()
                && !string.IsNullOrEmpty(newItem.Name)
                && !string.Equals(Name, newItem.Name, StringComparison.Ordinal)
                && string.Equals(Name, System.IO.Path.GetFileName(ContainingFolderPath), StringComparison.Ordinal))
            {
                if (string.Equals(ForcedSortName, Name, StringComparison.Ordinal))
                {
                    ForcedSortName = null;
                }

                Name = newItem.Name;
                updateType |= ItemUpdateType.MetadataImport;
            }

            return updateType;
        }

        /// <inheritdoc />
        public override bool BeforeMetadataRefresh(bool replaceAllMetadata)
        {
            var hasChanges = base.BeforeMetadataRefresh(replaceAllMetadata);

            if (ProductionYear is null)
            {
                var info = LibraryManager.ParseName(Name);

                var yearInName = info.Year;

                if (yearInName.HasValue)
                {
                    ProductionYear = yearInName;
                    hasChanges = true;
                }
                else
                {
                    // Try to get the year from the folder name
                    if (!IsInMixedFolder)
                    {
                        info = LibraryManager.ParseName(System.IO.Path.GetFileName(ContainingFolderPath));

                        yearInName = info.Year;

                        if (yearInName.HasValue)
                        {
                            ProductionYear = yearInName;
                            hasChanges = true;
                        }
                    }
                }
            }

            return hasChanges;
        }
    }
}
