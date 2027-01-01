using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using MediaBrowser.Controller.Drawing;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Model.Entities;

namespace MediaBrowser.Providers.BoxSets;

/// <summary>
/// Cover of a collection that has none of its own, made of the posters of its items.
/// </summary>
/// <remarks>
/// The name of the file tells a generated cover from a real one, and contains a hash of the posters
/// used, so a change of the items or of their posters is noticed.
/// </remarks>
public static class BoxSetCover
{
    private const string Prefix = "collage-";
    private const string LandscapePrefix = Prefix + "landscape-";
    private const string OwnPrefix = "own-";
    private const string Version = "1";
    private const int MaxPosters = 4;

    /// <summary>
    /// Checks whether an image is a generated cover.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="folder">The internal metadata folder of the collection.</param>
    /// <returns>Whether the image was generated.</returns>
    public static bool IsGenerated(ItemImageInfo? image, string folder)
        => HasPrefix(image, folder, Prefix);

    /// <summary>
    /// Checks whether an image is a copy made by <see cref="CopyOwn"/>.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="folder">The internal metadata folder of the collection.</param>
    /// <returns>Whether the image is a copy of a hand-maintained image.</returns>
    public static bool IsOwn(ItemImageInfo? image, string folder)
        => HasPrefix(image, folder, OwnPrefix);

    /// <summary>
    /// Copies a hand-maintained image to the internal metadata folder. The server deletes image files when it
    /// replaces them, so it must never get to know the original.
    /// </summary>
    /// <param name="image">The path of the image, or null if there is none.</param>
    /// <param name="folder">The internal metadata folder of the collection.</param>
    /// <returns>The path of the copy, or null if there is no image.</returns>
    public static string? CopyOwn(string? image, string folder)
    {
        if (image is null)
        {
            return null;
        }

        var path = Path.Combine(folder, OwnPrefix + GetHash([image]) + Path.GetExtension(image).ToLowerInvariant());
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(folder);
            var temporaryPath = Path.Combine(folder, "tmp-" + Path.GetFileName(path));
            File.Copy(image, temporaryPath, true);
            File.Move(temporaryPath, path, true);
        }

        return path;
    }

    /// <summary>
    /// Sets the cover of a collection.
    /// </summary>
    /// <param name="item">The collection.</param>
    /// <param name="path">The path of the image.</param>
    /// <returns>Whether the cover changed.</returns>
    public static bool Set(BaseItem item, string path)
        => Set(item, ImageType.Primary, path);

    private static bool Set(BaseItem item, ImageType type, string path)
    {
        if (string.Equals(item.GetImageInfo(type, 0)?.Path, path, StringComparison.Ordinal))
        {
            return false;
        }

        item.SetImage(
            new ItemImageInfo
            {
                Path = path,
                Type = type,
                DateModified = File.GetLastWriteTimeUtc(path)
            },
            0);

        return true;
    }

    /// <summary>
    /// Makes an image the only background of a collection.
    /// </summary>
    /// <param name="item">The collection.</param>
    /// <param name="path">The path of the image.</param>
    /// <returns>Whether the background changed.</returns>
    public static bool SetBackground(BaseItem item, string path)
    {
        var current = item.GetImages(ImageType.Backdrop).ToArray();
        if (current.Length == 1 && string.Equals(current[0].Path, path, StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var image in current)
        {
            item.RemoveImage(image);
        }

        item.SetImage(
            new ItemImageInfo
            {
                Path = path,
                Type = ImageType.Backdrop,
                DateModified = File.GetLastWriteTimeUtc(path)
            },
            0);

        return true;
    }

    /// <summary>
    /// Creates or updates the cover, unless the collection has a real one.
    /// </summary>
    /// <param name="item">The collection.</param>
    /// <param name="getChildren">Gets the items of the collection.</param>
    /// <param name="folder">The internal metadata folder of the collection.</param>
    /// <param name="imageProcessor">Instance of the <see cref="IImageProcessor"/> interface.</param>
    /// <returns>Whether the cover of the collection changed.</returns>
    public static bool Update(BoxSet item, Func<IReadOnlyList<BaseItem>> getChildren, string folder, IImageProcessor imageProcessor)
        => UpdateFromSources(item, () => SelectSources(getChildren()), folder, imageProcessor);

    /// <summary>
    /// Creates or updates the landscape image, which is shown where the covers are wide. A background serves as well, so this is only
    /// for a collection without one.
    /// </summary>
    /// <param name="item">The collection.</param>
    /// <param name="getChildren">Gets the items of the collection.</param>
    /// <param name="folder">The internal metadata folder of the collection.</param>
    /// <param name="imageProcessor">Instance of the <see cref="IImageProcessor"/> interface.</param>
    /// <returns>Whether the landscape image of the collection changed.</returns>
    public static bool UpdateLandscape(BoxSet item, Func<IReadOnlyList<BaseItem>> getChildren, string folder, IImageProcessor imageProcessor)
    {
        var current = item.GetImageInfo(ImageType.Thumb, 0);
        if (current is not null && !IsGenerated(current, folder))
        {
            return false;
        }

        if (item.HasImage(ImageType.Backdrop))
        {
            if (current is not null)
            {
                item.RemoveImage(current);
            }

            return current is not null;
        }

        var sources = SelectSources(getChildren());
        if (sources.Count == 0 || (sources.Count > 1 && !imageProcessor.SupportsImageCollageCreation))
        {
            return false;
        }

        // The poster of a single title would not fill the width
        var images = sources.Count > 1
            ? sources.Select(i => i.GetImagePath(ImageType.Primary, 0)).ToArray()
            : new[] { ImageType.Thumb, ImageType.Backdrop }
                .Select(i => sources[0].GetImageInfo(i, 0))
                .Where(IsUsable)
                .Select(i => i!.Path)
                .Take(1)
                .ToArray();
        if (images.Length == 0)
        {
            return false;
        }

        return Create(
            item,
            ImageType.Thumb,
            images,
            Path.Combine(folder, GetFileName(images, LandscapePrefix)),
            imageProcessor,
            new ImageCollageOptions
            {
                InputPaths = images,
                Width = 1280,
                Height = 720,
                Columns = IsSquare(sources) ? 2 : 3
            });
    }

    /// <summary>
    /// Checks whether the cover of a folder may be a copy of the cover of a title in it, made by a former version.
    /// </summary>
    /// <param name="item">The folder.</param>
    /// <param name="folder">The internal metadata folder of the folder.</param>
    /// <returns>Whether it is a copy or was uploaded.</returns>
    public static bool MayBeFormerCopy(Folder item, string folder)
        => item.GetImageInfo(ImageType.Primary, 0) is { } current && !IsGenerated(current, folder) && IsIn(current, folder);

    /// <summary>
    /// Creates or updates the cover of a folder from the first titles in it, unless it has a real one.
    /// </summary>
    /// <param name="item">The folder.</param>
    /// <param name="children">The first titles in the folder, in order.</param>
    /// <param name="folder">The internal metadata folder of the folder.</param>
    /// <param name="imageProcessor">Instance of the <see cref="IImageProcessor"/> interface.</param>
    /// <returns>Whether the cover of the folder changed.</returns>
    public static bool UpdateFolder(Folder item, IReadOnlyList<BaseItem> children, string folder, IImageProcessor imageProcessor)
    {
        var sources = children.Where(HasPoster).ToArray();

        // Former versions copied the cover of a single title. The copy would be found again, so it has to go
        var current = item.GetImageInfo(ImageType.Primary, 0);
        if (current is not null
            && MayBeFormerCopy(item, folder)
            && sources.Any(i => HasSameContent(i.GetImagePath(ImageType.Primary, 0), current.Path)))
        {
            item.RemoveImage(current);
            File.Delete(current.Path);
        }

        return UpdateFromSources(item, () => sources.DistinctBy(GetTitleKey).Take(MaxPosters).ToArray(), folder, imageProcessor);
    }

    /// <summary>
    /// Deletes generated covers and copies that are no longer in use.
    /// </summary>
    /// <param name="item">The collection.</param>
    /// <param name="folder">The internal metadata folder of the collection.</param>
    public static void DeleteUnused(BaseItem item, string folder)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        var used = item.ImageInfos.Select(i => i.Path).ToHashSet(StringComparer.Ordinal);
        foreach (var file in Directory.GetFiles(folder, Prefix + "*").Concat(Directory.GetFiles(folder, OwnPrefix + "*")))
        {
            if (!used.Contains(file))
            {
                File.Delete(file);
            }
        }
    }

    /// <summary>
    /// Selects the items whose posters make up the cover: the oldest ones, every title once however many editions there are.
    /// </summary>
    /// <param name="children">The items of the collection.</param>
    /// <returns>Up to four items with a poster.</returns>
    public static IReadOnlyList<BaseItem> SelectSources(IReadOnlyList<BaseItem> children)
        => Order(children.Select(i => i is Episode { Series: { } series } && HasPoster(series) ? series : i))
            .Where(HasPoster)
            .DistinctBy(GetTitleKey)
            .Take(MaxPosters)
            .ToArray();

    /// <summary>
    /// Orders the items of a collection by age, the standard edition of a title ahead of the others.
    /// </summary>
    /// <param name="children">The items of the collection.</param>
    /// <returns>The ordered items.</returns>
    public static IEnumerable<BaseItem> Order(IEnumerable<BaseItem> children)
        => children
            .OrderBy(i => i.PremiereDate ?? (i.ProductionYear is > 0 and < 9999 ? new DateTime(i.ProductionYear.Value, 1, 1, 0, 0, 0, DateTimeKind.Utc) : DateTime.MaxValue))
            .ThenBy(i => !string.IsNullOrEmpty((i as IHasEdition)?.Edition))
            .ThenBy(i => i.Name, StringComparer.Ordinal)
            .ThenBy(i => i.Id);

    /// <summary>
    /// Arranges the posters for the renderer, which fills the two columns one after the other.
    /// </summary>
    /// <param name="posters">Two to four posters in reading order.</param>
    /// <returns>The four posters, by column.</returns>
    public static string[] Arrange(IReadOnlyList<string> posters)
        => posters.Count switch
        {
            2 => [posters[0], posters[1], posters[1], posters[0]],
            3 => [posters[0], posters[2], posters[1], posters[0]],
            _ => [posters[0], posters[2], posters[1], posters[3]]
        };

    private static bool UpdateFromSources(Folder item, Func<IReadOnlyList<BaseItem>> getSources, string folder, IImageProcessor imageProcessor)
    {
        var current = item.GetImageInfo(ImageType.Primary, 0);
        if (current is not null && !IsGenerated(current, folder))
        {
            return false;
        }

        var sources = getSources();
        if (sources.Count == 0 || (sources.Count > 1 && !imageProcessor.SupportsImageCollageCreation))
        {
            return false;
        }

        var posters = sources.Select(i => i.GetImagePath(ImageType.Primary, 0)).ToArray();
        return Create(
            item,
            ImageType.Primary,
            posters,
            Path.Combine(folder, GetFileName(posters, Prefix)),
            imageProcessor,
            new ImageCollageOptions
            {
                InputPaths = posters.Length == 1 ? posters : Arrange(posters),
                Width = 800,
                Height = IsSquare(sources) ? 800 : 1200
            });
    }

    private static bool Create(BaseItem item, ImageType type, string[] images, string path, IImageProcessor imageProcessor, ImageCollageOptions options)
    {
        if (string.Equals(item.GetImageInfo(type, 0)?.Path, path, StringComparison.Ordinal) && File.Exists(path))
        {
            return false;
        }

        var folder = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(folder);
        if (!File.Exists(path))
        {
            var temporaryPath = Path.Combine(folder, "tmp-" + Path.GetFileName(path));
            if (images.Length == 1)
            {
                File.Copy(images[0], temporaryPath, true);
            }
            else
            {
                options.OutputPath = temporaryPath;
                imageProcessor.CreateImageCollage(options, item.Name);
            }

            File.Move(temporaryPath, path, true);
        }

        Set(item, type, path);
        return true;
    }

    private static bool IsSquare(IReadOnlyList<BaseItem> sources)
        => sources.All(i => i is MusicAlbum or Audio or MusicArtist);

    private static bool HasPrefix(ItemImageInfo? image, string folder, string prefix)
        => image is not null
            && Path.GetFileName(image.Path).StartsWith(prefix, StringComparison.Ordinal)
            && IsIn(image, folder);

    private static bool IsIn(ItemImageInfo image, string folder)
        => string.Equals(Path.GetDirectoryName(image.Path), Path.TrimEndingDirectorySeparator(folder), StringComparison.Ordinal);

    private static bool HasSameContent(string path, string otherPath)
    {
        var file = new FileInfo(path);
        var other = new FileInfo(otherPath);
        return file.Exists
            && other.Exists
            && file.Length == other.Length
            && File.ReadAllBytes(path).AsSpan().SequenceEqual(File.ReadAllBytes(otherPath));
    }

    private static bool HasPoster(BaseItem item)
        => IsUsable(item.GetImageInfo(ImageType.Primary, 0));

    private static bool IsUsable(ItemImageInfo? image)
        => image is { IsLocalFile: true } && Path.HasExtension(image.Path) && File.Exists(image.Path);

    private static string GetTitleKey(BaseItem item)
    {
        foreach (var provider in new[] { MetadataProvider.Tmdb, MetadataProvider.Imdb })
        {
            var id = item.GetProviderId(provider);
            if (!string.IsNullOrEmpty(id))
            {
                return string.Join('|', item.GetType().Name, provider, id);
            }
        }

        return item.Id.ToString("N", CultureInfo.InvariantCulture);
    }

    private static string GetFileName(string[] posters, string prefix)
        => prefix + GetHash(posters) + (posters.Length == 1 ? Path.GetExtension(posters[0]) : ".jpg");

    private static string GetHash(string[] posters)
    {
        var content = new StringBuilder(Version);
        foreach (var poster in posters)
        {
            content.Append('\n').Append(poster).Append('|').Append(File.GetLastWriteTimeUtc(poster).Ticks.ToString(CultureInfo.InvariantCulture));
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content.ToString())))[..16];
    }
}
