using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;

namespace MediaBrowser.Controller.Collections;

/// <summary>
/// Collections made from the tags of movies and series: <c>fav-NAME</c> and <c>topic-NAME</c>.
/// </summary>
/// <remarks>
/// They always hold exactly the items with the tag. The name of their folder tells them from other collections, as it
/// is the one thing that no refresh or edit changes.
/// </remarks>
public static class TagCollection
{
    /// <summary>
    /// The end of the path of all collections made from a tag.
    /// </summary>
    public const string PathSuffix = " [tag] [boxset]";

    private const string FavoritesPrefix = "fav-";
    private const string TopicPrefix = "topic-";

    /// <summary>
    /// Gets the name of the collection a tag stands for.
    /// </summary>
    /// <param name="tag">The tag.</param>
    /// <param name="name">The name of the collection.</param>
    /// <returns>Whether the tag stands for a collection.</returns>
    public static bool TryGetName(string? tag, [NotNullWhen(true)] out string? name)
    {
        name = null;
        if (GetRest(tag, FavoritesPrefix) is { } person)
        {
            name = "Favoriten von " + person;
        }
        else if (GetRest(tag, TopicPrefix) is { } topic)
        {
            name = topic;
        }

        return name is not null;
    }

    /// <summary>
    /// Gets a value indicating whether a path is the one of a collection made from a tag.
    /// </summary>
    /// <param name="path">The path of the collection.</param>
    /// <returns>Whether the collection is made from a tag.</returns>
    public static bool IsPath(string? path)
        => path is not null && path.EndsWith(PathSuffix, StringComparison.Ordinal);

    /// <summary>
    /// Gets the beginning of the sort name that puts the collections in order: favorites, topics, all others.
    /// </summary>
    /// <param name="path">The path of the collection.</param>
    /// <returns>The beginning of the sort name. It starts with a space, which no other sort name does.</returns>
    public static string GetSortPrefix(string? path)
    {
        if (!IsPath(path))
        {
            return string.Empty;
        }

        return Path.GetFileName(path)!.StartsWith(FavoritesPrefix, StringComparison.OrdinalIgnoreCase) ? " 1 " : " 2 ";
    }

    /// <summary>
    /// Removes the tags of collections that the NFO does not have any more. Other tags are left alone, as they are
    /// gathered from several sources.
    /// </summary>
    /// <param name="tags">The tags of the item.</param>
    /// <param name="nfoTags">The tags in the NFO.</param>
    /// <returns>The remaining tags.</returns>
    public static string[] RemoveStale(string[] tags, IReadOnlyCollection<string> nfoTags)
        => tags.Where(i => !TryGetName(i, out _) || nfoTags.Contains(i, StringComparer.OrdinalIgnoreCase)).ToArray();

    private static string? GetRest(string? tag, string prefix)
    {
        tag = tag?.Trim();
        if (tag is null || !tag.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var rest = tag[prefix.Length..].Trim();
        return rest.Length == 0 ? null : rest;
    }
}
