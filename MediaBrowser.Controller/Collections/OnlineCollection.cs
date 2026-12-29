using System;
using System.Linq;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Model.Entities;

namespace MediaBrowser.Controller.Collections;

/// <summary>
/// The collection an online database has a movie in.
/// </summary>
/// <param name="Name">The name of the collection.</param>
/// <param name="TmdbId">The TMDb id of the collection, null if a plugin named it.</param>
public sealed record OnlineCollection(string Name, string? TmdbId)
{
    /// <summary>
    /// Gets a value indicating whether a plugin named the collection. It has an option of its own for that, the one of the library is about TMDb.
    /// </summary>
    public bool IsFromPlugin => TmdbId is null;

    /// <summary>
    /// Gets the collection of an item whose NFO names none.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The collection, or null if there is none.</returns>
    public static OnlineCollection? Get(BaseItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (item is not Movie { CollectionNames: not { Length: > 0 } } movie || string.IsNullOrWhiteSpace(movie.CollectionName))
        {
            return null;
        }

        var tmdbId = movie.GetProviderId(MetadataProvider.TmdbCollection);
        return new OnlineCollection(movie.CollectionName.Trim(), string.IsNullOrEmpty(tmdbId) ? null : tmdbId);
    }

    /// <summary>
    /// Checks whether a collection is this one.
    /// </summary>
    /// <param name="name">The name of the other collection.</param>
    /// <param name="tmdbId">The TMDb id of the other collection, if known.</param>
    /// <returns>Whether the names or the ids are equal.</returns>
    public bool IsSame(string? name, string? tmdbId)
        => string.Equals(Name, name?.Trim(), StringComparison.OrdinalIgnoreCase)
            || (TmdbId is not null && string.Equals(TmdbId, tmdbId?.Trim(), StringComparison.Ordinal));

    /// <summary>
    /// Changes the collections of an item the way its NFO is changed.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="former">The collection of the former match, or null.</param>
    /// <param name="current">The collection to add, or null.</param>
    public static void Replace(IHasNfoCollections item, OnlineCollection? former, OnlineCollection? current)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (former is not null)
        {
            var left = IHasNfoCollections.Get(item).Where(i => former.IsSame(i.Name, i.TmdbId)).Select(i => i.Name).ToList();
            item.CollectionNames = (item.CollectionNames ?? []).Except(left).ToArray();
            item.FormerCollectionNames = (item.FormerCollectionNames ?? []).Union(left).Append(former.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            left.ForEach(i => item.CollectionTmdbIds?.Remove(i));
        }

        if (current is not null && !IHasNfoCollections.Get(item).Any(i => current.IsSame(i.Name, i.TmdbId)))
        {
            IHasNfoCollections.Add(item, current.Name, current.TmdbId);
        }

        if (item is Movie { CollectionNames.Length: > 0 } movie)
        {
            movie.CollectionName = movie.CollectionNames[0];
        }
    }
}
