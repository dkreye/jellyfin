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
    /// Checks whether nothing may be fetched for an item, because a user said that no online database has it or its series.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether online providers must be skipped.</returns>
    public static bool IsUnmatched(BaseItem item)
        => item.IsUnmatched || item switch
        {
            Season season => season.Series?.IsUnmatched == true,
            Episode episode => episode.Series?.IsUnmatched == true,
            _ => false
        };

    /// <summary>
    /// Checks whether an item has an id of an online database. That of its collection does not count.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether the item has a match.</returns>
    public static bool HasMatch(BaseItem item)
        => GetMatches(item).Any();

    /// <summary>
    /// Gets the online databases an item has an id of. That of its collection does not count.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The names of the databases.</returns>
    public static IEnumerable<string> GetMatches(BaseItem item)
        => item.ProviderIds
            .Where(i => !string.IsNullOrEmpty(i.Value) && !string.Equals(i.Key, nameof(MetadataProvider.TmdbCollection), StringComparison.OrdinalIgnoreCase))
            .Select(i => i.Key);

    /// <summary>
    /// Removes everything a wrong match may have brought. Locked fields and what only an NFO can give stay.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="libraryManager">Instance of the <see cref="ILibraryManager"/> interface.</param>
    /// <param name="seasonName">Gets the name of a season without a match.</param>
    public static void Reset(BaseItem item, ILibraryManager libraryManager, Func<Season, string?> seasonName)
    {
        // A locked item would not read its NFO
        item.IsLocked = false;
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
        return (string.IsNullOrWhiteSpace(info?.Name) ? name : info.Name, info?.Year);
    }

    [GeneratedRegex(@"\s*\{[^{}]*\}\s*", RegexOptions.CultureInvariant)]
    private static partial Regex AdditionRegex();
}
