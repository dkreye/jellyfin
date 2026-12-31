using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;

namespace MediaBrowser.Providers.Manager;

/// <summary>
/// Turns an item into one that no online database knows.
/// </summary>
internal static partial class UnmatchedItem
{
    /// <summary>
    /// Checks whether an NFO has none of the ids of its item, so that the item belongs to another match or to none.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="nfo">What the NFO says.</param>
    /// <returns>Whether the match of the item is gone.</returns>
    public static bool IsMatchGone(BaseItem item, BaseItem nfo)
        => item.HasMatch() && !item.GetMatches().Any(i => nfo.ProviderIds.TryGetValue(i, out var id) && string.Equals(id, item.ProviderIds[i], StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Takes over the ids of an NFO. Those it does not have were never assigned.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="nfo">What the NFO says.</param>
    public static void TakeIds(BaseItem item, BaseItem nfo)
    {
        var ids = new Dictionary<string, string>(item.ProviderIds, StringComparer.OrdinalIgnoreCase);
        foreach (var key in item.GetMatches())
        {
            ids.Remove(key);
        }

        foreach (var key in nfo.GetMatches())
        {
            ids[key] = nfo.ProviderIds[key];
        }

        item.ProviderIds = ids;
    }

    /// <summary>
    /// Removes everything a wrong match may have brought. Locked fields and what only an NFO can give stay.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="libraryManager">Instance of the <see cref="ILibraryManager"/> interface.</param>
    /// <param name="seasonName">Gets the name of a season without a match.</param>
    public static void Reset(BaseItem item, ILibraryManager libraryManager, Func<Season, string?> seasonName)
    {
        item.ProviderIds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var (name, year) = GetName(item, libraryManager, seasonName);
        if (!string.IsNullOrWhiteSpace(name) && !IsLocked(MetadataField.Name))
        {
            item.Name = name;
        }

        item.ProductionYear = year;
        item.ForcedSortName = null;
        item.OriginalTitle = null;
        item.OriginalLanguage = null;
        item.HomePageUrl = null;
        item.Tagline = null;
        item.CommunityRating = null;
        item.CriticRating = null;
        item.PremiereDate = null;
        item.EndDate = null;
        item.RemoteTrailers = [];
        item.Ratings = ItemRating.Merge(item.Ratings?.Where(i => i.Source == ItemRating.NfoSource), null);

        if (!IsLocked(MetadataField.Overview))
        {
            item.Overview = null;
        }

        if (!IsLocked(MetadataField.Genres))
        {
            item.Genres = [];
        }

        if (!IsLocked(MetadataField.Studios))
        {
            item.Studios = [];
        }

        if (!IsLocked(MetadataField.ProductionLocations))
        {
            item.ProductionLocations = [];
        }

        if (!IsLocked(MetadataField.OfficialRating))
        {
            item.OfficialRating = null;
        }

        if (!IsLocked(MetadataField.Tags))
        {
            // No online database has these
            item.Tags = item.Tags.Where(i => TagCollection.TryGetName(i, out _)).ToArray();
        }

        switch (item)
        {
            case Movie { CollectionNames: not { Length: > 0 } } movie when !string.IsNullOrEmpty(movie.CollectionName):
                movie.FormerCollectionNames = (movie.FormerCollectionNames ?? []).Union([movie.CollectionName]).ToArray();
                movie.CollectionName = null;
                break;
            case Series series:
                series.Status = null;
                series.AirDays = [];
                series.AirTime = null;
                break;
        }

        bool IsLocked(MetadataField field) => item.LockedFields.Contains(field);
    }

    /// <summary>
    /// Gets the year in the name of the file or folder.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="libraryManager">Instance of the <see cref="ILibraryManager"/> interface.</param>
    /// <returns>The year, if there is one.</returns>
    public static int? GetYear(BaseItem item, ILibraryManager libraryManager)
        => GetName(item, libraryManager, _ => null).Year;

    private static (string? Name, int? Year) GetName(BaseItem item, ILibraryManager libraryManager, Func<Season, string?> seasonName)
    {
        if (item is Season season)
        {
            return (seasonName(season), null);
        }

        // The name of a collection is not one of a file
        if (item is BoxSet || string.IsNullOrEmpty(item.Path))
        {
            return (null, null);
        }

        var isFolder = item.IsFolder || item is Video { VideoType: VideoType.Dvd or VideoType.BluRay };
        var name = isFolder ? Path.GetFileName(item.Path) : Path.GetFileNameWithoutExtension(item.Path);
        if (item is Episode)
        {
            return (name, null);
        }

        // Additions like {edition-Director's Cut} are not part of the title
        var plainName = AdditionRegex().Replace(name, " ").Trim();
        var info = libraryManager.ParseName(plainName.Length == 0 ? name : plainName);
        var year = info?.Year;
        if (year is null && item is Movie { IsInMixedFolder: false })
        {
            year = libraryManager.ParseName(Path.GetFileName(item.ContainingFolderPath))?.Year;
        }

        return (string.IsNullOrWhiteSpace(info?.Name) ? name : info.Name, year);
    }

    [GeneratedRegex(@"\s*\{[^{}]*\}\s*", RegexOptions.CultureInvariant)]
    private static partial Regex AdditionRegex();
}
