using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Emby.Server.Implementations.Library;
using MediaBrowser.Common.Extensions;
using Microsoft.Extensions.Logging;

namespace Emby.Server.Implementations.IO;

/// <summary>
/// Text files named NAME.link that stand for the file or folder NAME, whose content is somewhere else in a movie library.
/// They hold the end of the path of the target, or a path starting with ./ or ../ relative to the link. Empty ones look for NAME.
/// </summary>
/// <remarks>
/// Every link gets a symbolic link in the data folder. For a folder that is what the library sees.
/// A file is seen next to its link instead, so it has its own metadata files there; the symbolic link only remembers the target.
/// </remarks>
public sealed class MediaLinks
{
    private const string Extension = ".link";

    // Holds the path of the folder the links are in
    private const string OriginExtension = ".origin";

    private static readonly TimeSpan _indexAge = TimeSpan.FromMinutes(1);

    private static readonly EnumerationOptions _indexOptions = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint
    };

    private readonly Lock _lock = new();

    private readonly ILogger _logger;

    private readonly string _linksPath;

    private readonly string? _librariesPath;

    private Dictionary<string, List<string>>? _index;

    private DateTime _indexed;

    /// <summary>
    /// Initializes a new instance of the <see cref="MediaLinks"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="linksPath">The folder for the symbolic links.</param>
    /// <param name="librariesPath">The folder with the definitions of the libraries.</param>
    public MediaLinks(ILogger logger, string linksPath, string? librariesPath)
    {
        _logger = logger;
        _linksPath = linksPath;
        _librariesPath = librariesPath;
    }

    /// <summary>
    /// Checks whether a file is a link.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>Whether it is a link.</returns>
    public static bool IsLink(string path)
        => path.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) && Path.GetFileNameWithoutExtension(path.AsSpan()).Length > 0;

    /// <summary>
    /// Gets what a link stands for.
    /// </summary>
    /// <param name="link">The path of the link.</param>
    /// <returns>The path in the library and the target, or null if there is none.</returns>
    public (string Path, FileSystemInfo Target)? Resolve(string link)
    {
        try
        {
            var folder = Path.GetDirectoryName(link)!;
            var name = Path.GetFileNameWithoutExtension(link);
            var path = Path.Combine(folder, name);
            if (File.Exists(path) || Directory.Exists(path))
            {
                return null;
            }

            var physicalFolder = GetPhysicalPath(folder);
            var symlink = GetSymlink(physicalFolder, name);
            var wanted = GetWanted(link, name, physicalFolder);

            var target = GetTargetOf(symlink);
            if (target is null || !IsWanted(target.FullName, wanted))
            {
                target = CreateSymlink(link, symlink, physicalFolder, wanted);
            }

            if (target is not DirectoryInfo)
            {
                return target is null ? null : (path, target);
            }

            // Folders may link each other
            if (physicalFolder != folder || IsIn(physicalFolder, target.FullName))
            {
                _logger.LogWarning("Ignoring link {Link}, a linked folder can't contain links to folders", link);
                return null;
            }

            return (symlink, target);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Error resolving link {Link}", link);
            return null;
        }
    }

    /// <summary>
    /// Gets the file that has the content of a file in a library.
    /// </summary>
    /// <param name="path">The path in the library.</param>
    /// <returns>The path of the target if there only is a link to it, else the same path.</returns>
    public string GetContentPath(string path)
        => HasOnlyLink(path) && Resolve(path + Extension)?.Target is FileInfo target ? target.FullName : path;

    /// <summary>
    /// Checks whether a file or folder comes from a link. The symbolic links are kept, so this also holds after the link was deleted.
    /// </summary>
    /// <param name="path">The path in the library.</param>
    /// <returns>Whether it is only known from a link.</returns>
    public bool IsFromLink(string path)
        => IsIn(path, _linksPath)
            || (!File.Exists(path)
                && Path.GetDirectoryName(path) is { } folder
                && new FileInfo(GetSymlink(GetPhysicalPath(folder), Path.GetFileName(path))).LinkTarget is not null);

    /// <summary>
    /// Deletes the link to a file or folder. The target is kept.
    /// </summary>
    /// <param name="path">The path in the library.</param>
    /// <returns>Whether it was a link.</returns>
    public bool Delete(string path)
    {
        string link;
        string symlink;
        if (HasOnlyLink(path))
        {
            link = path + Extension;
            symlink = GetSymlink(GetPhysicalPath(Path.GetDirectoryName(path)!), Path.GetFileName(path));
        }
        else if (Path.GetDirectoryName(path) is { } folder
            && string.Equals(Path.GetDirectoryName(folder), _linksPath, StringComparison.Ordinal)
            && File.Exists(folder + OriginExtension))
        {
            link = Path.Combine(File.ReadAllText(folder + OriginExtension), Path.GetFileName(path) + Extension);
            symlink = path;
        }
        else
        {
            return false;
        }

        File.Delete(link);
        lock (_lock)
        {
            DeleteSymlink(symlink);
        }

        return true;
    }

    private static bool HasOnlyLink(string path)
        => !string.IsNullOrEmpty(path) && File.Exists(path + Extension) && !File.Exists(path);

    private static bool IsIn(string path, string folder)
        => (path + Path.DirectorySeparatorChar).StartsWith(Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    // A full path, or the end of one with a leading separator
    private static (string Path, bool IsFull) GetWanted(string link, string name, string folder)
    {
        var text = File.ReadLines(link).Select(i => i.Trim()).FirstOrDefault(i => i.Length > 0) ?? name;
        text = text.Replace('\\', '/').TrimEnd('/');

        return text is "." or ".." || text.StartsWith("./", StringComparison.Ordinal) || text.StartsWith("../", StringComparison.Ordinal)
            ? (Path.GetFullPath(Path.Combine(folder, text)), true)
            : (Path.DirectorySeparatorChar + text.TrimStart('/').Replace('/', Path.DirectorySeparatorChar), false);
    }

    private static bool IsWanted(string path, (string Path, bool IsFull) wanted)
        => wanted.IsFull ? string.Equals(path, wanted.Path, StringComparison.Ordinal) : path.EndsWith(wanted.Path, StringComparison.Ordinal);

    private static FileSystemInfo? Get(string path)
        => File.Exists(path) ? new FileInfo(path) : Directory.Exists(path) ? new DirectoryInfo(path) : null;

    private static FileSystemInfo? GetTargetOf(string symlink)
        => new FileInfo(symlink).LinkTarget is { } target ? Get(target) : null;

    // Never touches the target, neither for files nor for folders
    private static void DeleteSymlink(string symlink)
    {
        if (new FileInfo(symlink).LinkTarget is null)
        {
            return;
        }

        if (OperatingSystem.IsWindows() && Directory.Exists(symlink))
        {
            Directory.Delete(symlink, false);
        }
        else
        {
            File.Delete(symlink);
        }
    }

    private string GetSymlink(string folder, string name)
        => Path.Combine(_linksPath, folder.GetMD5().ToString("N", CultureInfo.InvariantCulture), name);

    // Folders in a linked folder have the same links as the original ones
    private string GetPhysicalPath(string folder)
    {
        if (!IsIn(folder, _linksPath))
        {
            return folder;
        }

        var parts = Path.GetRelativePath(_linksPath, folder).Split(Path.DirectorySeparatorChar, 3);
        return parts.Length > 1 && GetTargetOf(Path.Combine(_linksPath, parts[0], parts[1])) is { } target
            ? Path.Combine([target.FullName, .. parts.Skip(2)])
            : folder;
    }

    private FileSystemInfo? CreateSymlink(string link, string symlink, string folder, (string Path, bool IsFull) wanted)
    {
        lock (_lock)
        {
            // Something changed since the paths were listed, if the link had a target or is new
            var isOutdated = new FileInfo(symlink).LinkTarget is not null || File.GetLastWriteTimeUtc(link) >= _indexed;
            var target = Find(link, wanted, isOutdated);
            DeleteSymlink(symlink);
            if (target is null)
            {
                return null;
            }

            var symlinkFolder = Path.GetDirectoryName(symlink)!;
            Directory.CreateDirectory(symlinkFolder);
            File.WriteAllText(symlinkFolder + OriginExtension, folder);
            if (target is DirectoryInfo)
            {
                Directory.CreateSymbolicLink(symlink, target.FullName);
            }
            else
            {
                File.CreateSymbolicLink(symlink, target.FullName);
            }

            _logger.LogInformation("Link {Link} stands for {Target}", link, target.FullName);
            return target;
        }
    }

    private FileSystemInfo? Find(string link, (string Path, bool IsFull) wanted, bool isOutdated)
    {
        var libraries = GetMovieLibraries();
        if (wanted.IsFull)
        {
            var target = libraries.Any(i => IsIn(wanted.Path, i)) ? Get(wanted.Path) : null;
            if (target is null)
            {
                _logger.LogWarning("Ignoring link {Link}, there is no {Target} in a movie library", link, wanted.Path);
            }

            return target;
        }

        var matches = Search(wanted.Path);
        if (matches.Count != 1 && (isOutdated || DateTime.UtcNow - _indexed > _indexAge))
        {
            _indexed = DateTime.UtcNow;
            _index = libraries
                .Where(Directory.Exists)
                .SelectMany(i => Directory.EnumerateFileSystemEntries(i, "*", _indexOptions))
                .Distinct(StringComparer.Ordinal)
                .GroupBy(i => Path.GetFileName(i), StringComparer.Ordinal)
                .ToDictionary(i => i.Key, i => i.ToList(), StringComparer.Ordinal);
            matches = Search(wanted.Path);
        }

        if (matches.Count == 1)
        {
            return matches[0];
        }

        _logger.LogWarning(
            "Ignoring link {Link}, {Count} paths in the movie libraries end with {Target}: {Paths}",
            link,
            matches.Count,
            wanted.Path,
            matches.Select(i => i.FullName));
        return null;
    }

    private List<FileSystemInfo> Search(string end)
        => (_index?.GetValueOrDefault(Path.GetFileName(end)) ?? [])
            .Where(i => i.EndsWith(end, StringComparison.Ordinal) && !IgnorePatterns.ShouldIgnore(i))
            .Select(Get)
            .OfType<FileSystemInfo>()
            .ToList();

    private List<string> GetMovieLibraries()
        => _librariesPath is null || !Directory.Exists(_librariesPath)
            ? []
            : Directory.EnumerateDirectories(_librariesPath)
                .Where(i => File.Exists(Path.Combine(i, "movies.collection")))
                .SelectMany(i => Directory.EnumerateFiles(i, "*.mblink"))
                .Select(i => Path.TrimEndingDirectorySeparator(File.ReadAllText(i).Trim()))
                .Where(i => i.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .ToList();
}
