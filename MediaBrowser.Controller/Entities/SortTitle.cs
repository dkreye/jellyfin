using System;
using System.Collections.Generic;
using System.Linq;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Model.Configuration;

namespace MediaBrowser.Controller.Entities;

/// <summary>
/// The sort title a movie, video or series gets if it has none: its title without the leading article.
/// </summary>
public static class SortTitle
{
    /// <summary>
    /// The articles by language. The English ones are those of the server configuration.
    /// </summary>
    private static readonly Dictionary<string, string[]> _articles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["de"] = ["der", "die", "das", "ein", "eine"],
        ["fr"] = ["le", "la", "les", "l'", "un", "une"],
        ["es"] = ["el", "la", "los", "las", "un", "una"],
        ["it"] = ["il", "lo", "la", "i", "gli", "le", "l'", "un", "uno", "una", "un'"],
        ["pt"] = ["o", "a", "os", "as", "um", "uma"],
        ["nl"] = ["de", "het", "een"],
        ["sv"] = ["den", "det", "de", "en", "ett"],
        ["da"] = ["den", "det", "de", "en", "et"],
        ["no"] = ["den", "det", "de", "en", "ei", "et"],
        ["hu"] = ["a", "az", "egy"]
    };

    /// <summary>
    /// Gives an item a sort title, unless it already has one.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="configuration">The server configuration.</param>
    public static void Fill(BaseItem item, ServerConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (string.IsNullOrEmpty(item.ForcedSortName) && !string.IsNullOrWhiteSpace(item.Name) && item is Series or (Video and not Episode))
        {
            item.ForcedSortName = Get(item, configuration);
        }
    }

    /// <summary>
    /// Checks whether an item has a sort title that is not just its title.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="configuration">The server configuration.</param>
    /// <returns>Whether the sort title was chosen by hand.</returns>
    public static bool IsOwn(BaseItem item, ServerConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(item);

        return !string.IsNullOrEmpty(item.ForcedSortName)
            && !string.Equals(item.ForcedSortName, Get(item, configuration), StringComparison.Ordinal);
    }

    private static string Get(BaseItem item, ServerConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var title = (item.Name ?? string.Empty).Trim();
        var isOriginal = !string.IsNullOrEmpty(item.OriginalLanguage)
            && string.Equals(title, item.OriginalTitle?.Trim(), StringComparison.OrdinalIgnoreCase);
        var language = isOriginal ? item.OriginalLanguage : item.GetPreferredMetadataLanguage();

        // Without the region, as in pt-BR
        language = language?.Split('-', '_')[0];
        var articles = string.Equals(language, "en", StringComparison.OrdinalIgnoreCase)
            ? configuration.SortRemoveWords
            : _articles.GetValueOrDefault(language ?? string.Empty, []);

        // An elided article has no space after it
        var comparable = title.Replace('’', '\'');
        var article = articles
            .Select(i => i.EndsWith('\'') ? i : i + " ")
            .FirstOrDefault(i => comparable.StartsWith(i, StringComparison.OrdinalIgnoreCase));

        return article is null ? title : title[article.Length..].TrimStart();
    }
}
