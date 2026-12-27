using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace MediaBrowser.Providers.BoxSets;

/// <summary>
/// Folder with hand-maintained data of a collection: a poster, a background and a <c>collection.nfo</c> with sort title and plot.
/// </summary>
/// <remarks>
/// The folders are only ever read. They are below the path in <see cref="PathVariable"/> and named like the collection.
/// </remarks>
public static class BoxSetFolder
{
    /// <summary>
    /// The environment variable with the path of the folders.
    /// </summary>
    public const string PathVariable = "JELLYFIN_COLLECTIONS_PATH";

    private static readonly string[] _posterNames = ["poster", "folder", "cover"];
    private static readonly string[] _backgroundNames = ["background", "backdrop", "fanart"];
    private static readonly string[] _extensions = [".jpg", ".jpeg", ".png", ".webp"];

    /// <summary>
    /// Finds the folder of a collection.
    /// </summary>
    /// <param name="root">The path of the folders.</param>
    /// <param name="name">The name of the collection.</param>
    /// <returns>The folder, or null if there is none.</returns>
    public static string? Find(string? root, string? name)
    {
        if (string.IsNullOrWhiteSpace(root) || string.IsNullOrWhiteSpace(name) || !Directory.Exists(root))
        {
            return null;
        }

        var key = GetKey(name);
        return key.Length == 0
            ? null
            : Directory.EnumerateDirectories(root)
                .Where(i => string.Equals(GetKey(Path.GetFileName(i)), key, StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.Ordinal)
                .FirstOrDefault();
    }

    /// <summary>
    /// Finds the poster in the folder of a collection.
    /// </summary>
    /// <param name="folder">The folder of the collection.</param>
    /// <returns>The path of the poster, or null if there is none.</returns>
    public static string? FindPoster(string? folder)
        => FindImage(folder, _posterNames);

    /// <summary>
    /// Finds the background in the folder of a collection.
    /// </summary>
    /// <param name="folder">The folder of the collection.</param>
    /// <returns>The path of the background, or null if there is none.</returns>
    public static string? FindBackground(string? folder)
        => FindImage(folder, _backgroundNames);

    /// <summary>
    /// Reads the <c>collection.nfo</c> in the folder of a collection.
    /// </summary>
    /// <param name="folder">The folder of the collection.</param>
    /// <returns>The sort title and the plot, null where missing.</returns>
    /// <exception cref="XmlException">The file is not valid.</exception>
    public static (string? SortTitle, string? Plot) ReadNfo(string? folder)
    {
        var path = folder is null ? null : Path.Combine(folder, "collection.nfo");
        if (!File.Exists(path))
        {
            return (null, null);
        }

        using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null });
        var root = XDocument.Load(reader).Root;
        return (GetValue("sorttitle"), GetValue("plot"));

        string? GetValue(string element)
        {
            var value = root?.Element(element)?.Value.Trim();
            return string.IsNullOrEmpty(value) ? null : value;
        }
    }

    private static string? FindImage(string? folder, string[] names)
    {
        if (folder is null)
        {
            return null;
        }

        var files = Directory.GetFiles(folder);
        return (from name in names
                from extension in _extensions
                from file in files
                where string.Equals(Path.GetFileName(file), name + extension, StringComparison.OrdinalIgnoreCase)
                select file).FirstOrDefault();
    }

    // Characters that are not allowed in file names may be left out or replaced by a space in the name of the folder
    private static string GetKey(string name)
    {
        var characters = name.Select(i => "\\/:*?\"<>|".Contains(i, StringComparison.Ordinal) ? ' ' : i).ToArray();
        return string.Join(' ', new string(characters).Split(' ', StringSplitOptions.RemoveEmptyEntries)).TrimEnd('.');
    }
}
