using System;
using System.Collections.Generic;
using System.Linq;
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
    /// Gets or sets the TMDb ids the NFO gives for <see cref="CollectionNames"/>. Null when no NFO with collections was read.
    /// </summary>
    Dictionary<string, string>? CollectionTmdbIds { get; set; }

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
