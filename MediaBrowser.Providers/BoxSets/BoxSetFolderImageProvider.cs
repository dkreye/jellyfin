using System;
using System.Collections.Generic;
using System.IO;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.IO;
using Microsoft.Extensions.Logging;

namespace MediaBrowser.Providers.BoxSets;

/// <summary>
/// Provides the hand-maintained poster and background of a collection, ahead of any image saved by the server.
/// </summary>
public class BoxSetFolderImageProvider : ILocalImageProvider, IHasOrder
{
    private readonly IFileSystem _fileSystem;
    private readonly ILogger<BoxSetFolderImageProvider> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BoxSetFolderImageProvider"/> class.
    /// </summary>
    /// <param name="fileSystem">Instance of the <see cref="IFileSystem"/> interface.</param>
    /// <param name="logger">Instance of the <see cref="ILogger{BoxSetFolderImageProvider}"/> interface.</param>
    public BoxSetFolderImageProvider(IFileSystem fileSystem, ILogger<BoxSetFolderImageProvider> logger)
    {
        _fileSystem = fileSystem;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "Collection Folder";

    /// <inheritdoc />
    public int Order => -100;

    /// <inheritdoc />
    public bool Supports(BaseItem item) => item is BoxSet;

    /// <inheritdoc />
    public IEnumerable<LocalImageInfo> GetImages(BaseItem item, IDirectoryService directoryService)
    {
        try
        {
            var folder = BoxSetFolder.Find(Environment.GetEnvironmentVariable(BoxSetFolder.PathVariable), item.Name);
            var images = new List<LocalImageInfo>();
            Add(BoxSetFolder.FindPoster(folder), ImageType.Primary);
            Add(BoxSetFolder.FindBackground(folder), ImageType.Backdrop);
            return images;

            void Add(string? image, ImageType type)
            {
                var path = BoxSetCover.CopyOwn(image, item.GetInternalMetadataPath());
                if (path is not null)
                {
                    images.Add(new LocalImageInfo { FileInfo = _fileSystem.GetFileInfo(path), Type = type });
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Error reading the images of collection {Name}", item.Name);
            return [];
        }
    }
}
