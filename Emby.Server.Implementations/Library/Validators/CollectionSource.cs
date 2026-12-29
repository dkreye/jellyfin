using System;
using System.Collections.Generic;
using System.Linq;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Entities;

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
    /// Gets how many items the collection needs. Of several libraries the one with the smallest number decides.
    /// </summary>
    public int MinSize { get; private set; } = int.MaxValue;

    /// <summary>
    /// Gets a value indicating whether <see cref="TmdbId"/> overrules the id the collection has, also if it is null.
    /// </summary>
    public bool IsAuthoritative => IsNamedByNfo && !_hasUnreadNfo;

    /// <summary>
    /// Adds a movie or series to all collections it names.
    /// </summary>
    /// <param name="sources">The collections by name.</param>
    /// <param name="item">The movie or series.</param>
    /// <param name="includeOnline">Whether to add a movie to the collection of TMDb if its NFO names none. To that of a plugin it always is.</param>
    /// <param name="minSize">How many items the library of the item wants a collection to have.</param>
    public static void Add(IDictionary<string, CollectionSource> sources, BaseItem item, bool includeOnline, int minSize = 1)
    {
        if (item is IHasNfoCollections { CollectionNames.Length: > 0 } nfo)
        {
            foreach (var (name, tmdbId) in IHasNfoCollections.Get(nfo))
            {
                var source = GetOrAdd(sources, name, minSize);
                source.ItemIds.Add(item.Id);
                source.IsNamedByNfo = true;
                source._hasUnreadNfo |= nfo.CollectionTmdbIds is null;
                Count(source._nfoTmdbIds, tmdbId);
            }
        }
        else if (OnlineCollection.Get(item) is { } collection && (includeOnline || collection.IsFromPlugin))
        {
            var source = GetOrAdd(sources, collection.Name, minSize);
            source.ItemIds.Add(item.Id);
            Count(source._onlineTmdbIds, collection.TmdbId);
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

    /// <summary>
    /// Gets the collections items have to leave, as their NFO does not name them any more.
    /// </summary>
    /// <param name="sources">The collections by name, with all their items.</param>
    /// <param name="items">The items that have left collections.</param>
    /// <returns>The ids of the items to remove, by name of the collection.</returns>
    public static IReadOnlyDictionary<string, HashSet<Guid>> GetFormer(IReadOnlyDictionary<string, CollectionSource> sources, IEnumerable<BaseItem> items)
    {
        var former = new Dictionary<string, HashSet<Guid>>();
        foreach (var item in items)
        {
            foreach (var name in (item as IHasNfoCollections)?.FormerCollectionNames ?? [])
            {
                // TMDb may still name it
                if (sources.TryGetValue(name, out var source) && source.ItemIds.Contains(item.Id))
                {
                    continue;
                }

                if (!former.TryGetValue(name, out var itemIds))
                {
                    itemIds = [];
                    former[name] = itemIds;
                }

                itemIds.Add(item.Id);
            }
        }

        return former;
    }

    private static CollectionSource GetOrAdd(IDictionary<string, CollectionSource> sources, string name, int minSize)
    {
        if (!sources.TryGetValue(name, out var source))
        {
            source = new CollectionSource();
            sources[name] = source;
        }

        source.MinSize = Math.Min(source.MinSize, minSize);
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
