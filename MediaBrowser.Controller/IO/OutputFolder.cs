using System;
using System.IO;
using System.Runtime.InteropServices;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.IO;

namespace MediaBrowser.Controller.IO;

/// <summary>
/// Keeps changed NFO files and new images in a separate folder if the media can only be read.
/// A file is found there under its full path and replaces the original one as a whole, until somebody moves it back.
/// </summary>
public static partial class OutputFolder
{
    /// <summary>
    /// The environment variable with the path of the folder. Without it, or without the folder, nothing is kept.
    /// </summary>
    public const string FolderVariable = "JELLYFIN_OUTPUT_DIR";

    // W_OK | X_OK
    private const int WriteAccess = 3;

    /// <summary>
    /// Gets the folder itself.
    /// </summary>
    /// <returns>The path, or null if there is no such folder.</returns>
    public static string? GetRoot()
    {
        var folder = Environment.GetEnvironmentVariable(FolderVariable);
        return string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder) ? null : folder;
    }

    /// <summary>
    /// Checks whether files can be kept in the folder.
    /// </summary>
    /// <returns>Whether there is a folder and it may be written.</returns>
    public static bool IsWritable()
        => GetRoot() is { } folder && IsWritable(folder);

    /// <summary>
    /// Checks whether files can be created in a folder, without creating one: on some network drives it could not be deleted again.
    /// </summary>
    /// <param name="folder">The path of the folder.</param>
    /// <returns>Whether the folder exists and may be written. Windows does not tell the latter.</returns>
    public static bool IsWritable(string folder)
        => Directory.Exists(folder) && (OperatingSystem.IsWindows() || Access(folder, WriteAccess) == 0);

    [LibraryImport("libc", EntryPoint = "access", StringMarshalling = StringMarshalling.Utf8)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int Access(string path, int mode);

    /// <summary>
    /// Gets the path of the changed version of a file.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>The path, whether there is such a file or not, or null if there is no folder for it.</returns>
    public static string? GetPath(string path)
    {
        if (GetRoot() is not { } folder)
        {
            return null;
        }

        var physicalPath = GetPhysicalPath(path);
        return Path.Join(folder, physicalPath[(Path.GetPathRoot(physicalPath)?.Length ?? 0)..]);
    }

    /// <summary>
    /// Gets the folder with the changed versions of the files of a folder.
    /// </summary>
    /// <param name="folder">The path of the folder.</param>
    /// <returns>The path, whether there is such a folder or not, or null if there is none for it.</returns>
    public static string? GetFolder(string folder)
        => Path.GetDirectoryName(GetPath(Path.Join(folder, "file")));

    /// <summary>
    /// Checks whether a file is a changed version.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>Whether it is in the folder.</returns>
    public static bool Contains(string path)
        => GetRoot() is { } folder && path.StartsWith(Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    /// <summary>
    /// Gets the version of an NFO that counts.
    /// </summary>
    /// <param name="path">The path of the NFO.</param>
    /// <returns>The path of the changed version if there is one, else the same path.</returns>
    public static string GetReadPath(string path)
        => GetPath(path) is { } output && File.Exists(output) ? output : path;

    /// <summary>
    /// Gets the version of an NFO that counts.
    /// </summary>
    /// <param name="directoryService">The directory service.</param>
    /// <param name="path">The path of the NFO.</param>
    /// <returns>The file, or null if there is none.</returns>
    public static FileSystemMetadata? GetNfo(this IDirectoryService directoryService, string path)
        => directoryService.GetFile(GetReadPath(path));

    // A linked folder has the same files as the original one
    private static string GetPhysicalPath(string path)
    {
        for (var folder = Path.GetDirectoryName(path); !string.IsNullOrEmpty(folder); folder = Path.GetDirectoryName(folder))
        {
            if (new DirectoryInfo(folder).LinkTarget is not null && Directory.ResolveLinkTarget(folder, true) is { } target)
            {
                return Path.Join(target.FullName, path[folder.Length..]);
            }
        }

        return path;
    }
}
