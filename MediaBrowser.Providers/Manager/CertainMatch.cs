using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Jellyfin.Extensions;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;

namespace MediaBrowser.Providers.Manager;

/// <summary>
/// Finds the search result that surely is the item, so that nobody has to check it: the title is the same and so is the year.
/// </summary>
internal sealed class CertainMatch
{
    private readonly bool _isSeries;

    /// <summary>
    /// Initializes a new instance of the <see cref="CertainMatch"/> class.
    /// </summary>
    /// <param name="info">What is known of the item.</param>
    /// <param name="libraryManager">Instance of the <see cref="ILibraryManager"/> interface.</param>
    public CertainMatch(ItemLookupInfo info, ILibraryManager libraryManager)
    {
        _isSeries = info is SeriesInfo;

        // The folder often has the original title and the file the translated one.
        // Without its own folder, and always for a series, the name is the title, maybe that of a former wrong match.
        var isFolderName = string.IsNullOrEmpty(info.Path)
            || string.Equals(info.Name, Path.GetFileName(info.Path), StringComparison.Ordinal)
            || (!_isSeries && string.Equals(info.Name, Path.GetFileName(Path.GetDirectoryName(info.Path)), StringComparison.Ordinal));
        var names = new List<string?> { isFolderName ? info.Name : _isSeries ? Path.GetFileName(info.Path) : null };
        if (!_isSeries && !Path.GetExtension(info.Path.AsSpan()).Contains(' '))
        {
            names.Add(Path.GetFileNameWithoutExtension(info.Path));
        }

        var parsed = names
            .Where(i => !string.IsNullOrWhiteSpace(i))
            .Select(i => libraryManager.ParseName(i!))
            .Where(i => !string.IsNullOrWhiteSpace(i.Name))
            .ToList();
        Names = parsed.Select(i => i.Name).DistinctBy(Normalize).ToList();
        Year = parsed.Select(i => i.Year).FirstOrDefault(i => i.HasValue) ?? info.Year;
    }

    /// <summary>
    /// Gets the names to search for, the best one first.
    /// </summary>
    public IReadOnlyList<string> Names { get; }

    /// <summary>
    /// Gets the year of the item, if it is known.
    /// </summary>
    public int? Year { get; }

    /// <summary>
    /// Finds the certain match.
    /// </summary>
    /// <param name="results">The search results, the most relevant one first.</param>
    /// <param name="titles">Gets the titles of a result.</param>
    /// <param name="year">Gets the year of a result.</param>
    /// <typeparam name="T">The type of the results.</typeparam>
    /// <returns>The match, or null if none is certain.</returns>
    public T? Find<T>(IEnumerable<T>? results, Func<T, IEnumerable<string?>> titles, Func<T, int?> year)
        where T : class
    {
        var names = Names.Select(Normalize).Where(i => i.Length > 0).ToHashSet(StringComparer.Ordinal);
        var sameTitle = (results ?? []).Where(i => titles(i).Any(title => names.Contains(Normalize(title)))).ToList();
        if (Year is null)
        {
            // The folders of series often have none
            return _isSeries && sameTitle.Count == 1 ? sameTitle[0] : null;
        }

        // Festivals and other countries may be a year off
        return sameTitle.Find(i => year(i) == Year) ?? sameTitle.Find(i => year(i) is int other && Math.Abs(other - Year.Value) == 1);
    }

    /// <summary>
    /// Leaves only letters and numbers, because file names cannot have every character.
    /// </summary>
    private static string Normalize(string? title)
        => string.Concat((title ?? string.Empty).Replace("ß", "ss", StringComparison.Ordinal).RemoveDiacritics().ToLowerInvariant().Where(i => char.IsLetter(i) || char.IsNumber(i)));
}
