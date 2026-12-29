using System;
using System.Collections.Generic;
using System.Linq;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Model.Entities;

namespace MediaBrowser.Controller.Entities;

/// <summary>
/// An item whose NFO can name the collections it belongs to.
/// </summary>
public interface IHasNfoCollections
{
    /// <summary>
    /// Gets or sets all collections named in the NFO.
    /// </summary>
    string[] CollectionNames { get; set; }

    /// <summary>
    /// Gets or sets the TMDb ids the NFO gives for <see cref="CollectionNames"/>. Null when no NFO was read, or not to its end.
    /// </summary>
    Dictionary<string, string>? CollectionTmdbIds { get; set; }

    /// <summary>
    /// Gets or sets the collections that are no longer named in the NFO and that the item still has to leave.
    /// </summary>
    string[] FormerCollectionNames { get; set; }

    /// <summary>
    /// Adds a collection named in the NFO.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="name">The name of the collection.</param>
    /// <param name="tmdbId">The TMDb id of the collection, if known.</param>
    static void Add(IHasNfoCollections item, string? name, string? tmdbId)
    {
        ArgumentNullException.ThrowIfNull(item);

        name = name?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return;
        }

        // The same collection, however it is written
        name = item.CollectionNames.FirstOrDefault(i => string.Equals(i, name, StringComparison.OrdinalIgnoreCase)) ?? name;

        item.CollectionTmdbIds ??= [];
        tmdbId = tmdbId?.Trim();
        if (tmdbId is not null && ProviderIdsExtensions.IsValidProviderId(nameof(MetadataProvider.TmdbCollection), tmdbId))
        {
            item.CollectionTmdbIds.TryAdd(name, tmdbId);
        }

        if (!item.CollectionNames.Contains(name))
        {
            item.CollectionNames = [.. item.CollectionNames, name];
        }
    }

    /// <summary>
    /// Forgets the collections of the NFO read before and notes those that are missing in the current one. Collections
    /// the item was added to by hand are not known here, so they are never affected.
    /// </summary>
    /// <param name="item">The stored item, before the data of the NFO is merged into it.</param>
    /// <param name="nfoItem">The data of the NFO.</param>
    static void Leave(IHasNfoCollections item, IHasNfoCollections nfoItem)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(nfoItem);

        // A broken file does not tell which collections are missing
        if (nfoItem.CollectionTmdbIds is null)
        {
            return;
        }

        var previousNames = item.CollectionNames ?? [];
        item.FormerCollectionNames = (item.FormerCollectionNames ?? []).Union(previousNames).Except(nfoItem.CollectionNames ?? [], StringComparer.OrdinalIgnoreCase).ToArray();

        if (previousNames.Length > 0)
        {
            item.CollectionNames = [];
            item.CollectionTmdbIds = null;

            // The first collection of the NFO takes the place of the one of TMDb
            if (item is Movie movie)
            {
                movie.CollectionName = null;
            }
        }
    }

    /// <summary>
    /// Gets the collections named in the NFO with their TMDb ids.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The names of the collections with their TMDb id, null where unknown.</returns>
    static IReadOnlyList<(string Name, string? TmdbId)> Get(IHasNfoCollections item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return (item.CollectionNames ?? []).Select(i => (i, item.CollectionTmdbIds?.GetValueOrDefault(i))).ToArray();
    }
}
