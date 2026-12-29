using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Jellyfin.Server.Implementations.Item;

/// <summary>
/// The database only knows upper and lower case of the letters A to Z. For others, like "ü", the usual spellings are tried.
/// </summary>
public static class TextVariants
{
    /// <summary>
    /// Gets the spellings of a text: as given, in lower case, in upper case and capitalized.
    /// </summary>
    /// <param name="text">The text, not empty.</param>
    /// <returns>The spellings.</returns>
    public static IEnumerable<string> Get(string text)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);

        var lower = text.ToLower(CultureInfo.InvariantCulture);
        return new[] { text, lower, text.ToUpper(CultureInfo.InvariantCulture), text[..1].ToUpper(CultureInfo.InvariantCulture) + lower[1..] };
    }

    /// <summary>
    /// Lowers a text the way the database does.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with the letters A to Z in lower case.</returns>
    public static string ToDatabaseLower(string text)
        => string.Concat(text.Select(i => char.IsAsciiLetterUpper(i) ? char.ToLowerInvariant(i) : i));
}
