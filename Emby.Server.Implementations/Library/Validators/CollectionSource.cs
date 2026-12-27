using System;
using System.Collections.Generic;
using System.Linq;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Model.Entities;

namespace Emby.Server.Implementations.Library.Validators;

/// <summary>
/// The movies and series that name a collection, and what they tell about it.
/// </summary>
public class CollectionSource
{
    private readonly Dictionary<string, int> _nfoTmdbIds = [];
    private readonly Dictionary<string, int> _onlineTmdbIds = [];
    private bool _hasUnreadNfo;

    /// <summary>
    /// Gets the ids of the movies and series.
    /// </summary>
    public HashSet<Guid> ItemIds { get; } = [];

    /// <summary>
    /// Gets the TMDb id most items give for the collection, NFO first. Null if there is none.
    /// </summary>
    public string? TmdbId => GetMostFrequent(_nfoTmdbIds) ?? GetMostFrequent(_onlineTmdbIds);

    /// <summary>
    /// Gets a value indicating whether an NFO names the collection.
    /// </summary>
    public bool IsNamedByNfo { get; private set; }

    /// <summary>
    /// Gets a value indicating whether <see cref="TmdbId"/> overrules the id the collection has, also if it is null.
    /// </summary>
    public bool IsAuthoritative => IsNamedByNfo && !_hasUnreadNfo;

    /// <summary>
    /// Adds a movie or series to all collections it names.
    /// </summary>
    /// <param name="sources">The collections by name.</param>
    /// <param name="item">The movie or series.</param>
    /// <param name="includeOnline">Whether to add a movie to the collection of TMDb if its NFO names none.</param>
    public static void Add(IDictionary<string, CollectionSource> sources, BaseItem item, bool includeOnline)
    {
        if (item is IHasNfoCollections { CollectionNames.Length: > 0 } nfo)
        {
            foreach (var (name, tmdbId) in IHasNfoCollections.Get(nfo))
            {
                var source = GetOrAdd(sources, name);
                source.ItemIds.Add(item.Id);
                source.IsNamedByNfo = true;
                source._hasUnreadNfo |= nfo.CollectionTmdbIds is null;
                Count(source._nfoTmdbIds, tmdbId);
            }
        }
        else if (includeOnline && item is Movie movie && !string.IsNullOrEmpty(movie.CollectionName))
        {
            var source = GetOrAdd(sources, movie.CollectionName);
            source.ItemIds.Add(item.Id);
            Count(source._onlineTmdbIds, movie.GetProviderId(MetadataProvider.TmdbCollection));
        }
    }

    /// <summary>
    /// Adds a movie or series to the collections of its tags.
    /// </summary>
    /// <param name="sources">The ids of the items by tag.</param>
    /// <param name="item">The movie or series.</param>
    public static void AddTags(IDictionary<string, HashSet<Guid>> sources, BaseItem item)
    {
        foreach (var tag in item.Tags.Where(i => TagCollection.TryGetName(i, out _)))
        {
            if (!sources.TryGetValue(tag, out var itemIds))
            {
                itemIds = [];
                sources[tag] = itemIds;
            }

            itemIds.Add(item.Id);
        }
    }

    private static CollectionSource GetOrAdd(IDictionary<string, CollectionSource> sources, string name)
    {
        if (!sources.TryGetValue(name, out var source))
        {
            source = new CollectionSource();
            sources[name] = source;
        }

        return source;
    }

    private static void Count(Dictionary<string, int> counts, string? id)
    {
        if (!string.IsNullOrEmpty(id))
        {
            counts[id] = counts.GetValueOrDefault(id) + 1;
        }
    }

    private static string? GetMostFrequent(Dictionary<string, int> counts)
        => counts.OrderByDescending(i => i.Value).ThenBy(i => i.Key, StringComparer.Ordinal).Select(i => i.Key).FirstOrDefault();
}
