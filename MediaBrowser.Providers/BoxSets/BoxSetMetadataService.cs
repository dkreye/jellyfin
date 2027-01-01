using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Drawing;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.IO;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Persistence;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.IO;
using MediaBrowser.Providers.Manager;
using Microsoft.Extensions.Logging;

namespace MediaBrowser.Providers.BoxSets;

/// <summary>
/// Service to manage boxset metadata.
/// </summary>
public class BoxSetMetadataService : MetadataService<BoxSet, BoxSetInfo>
{
    private readonly IImageProcessor _imageProcessor;

    /// <summary>
    /// Initializes a new instance of the <see cref="BoxSetMetadataService"/> class.
    /// </summary>
    /// <param name="serverConfigurationManager">Instance of the <see cref="IServerConfigurationManager"/>.</param>
    /// <param name="logger">Instance of the <see cref="ILogger"/> interface.</param>
    /// <param name="providerManager">Instance of the <see cref="IProviderManager"/> interface.</param>
    /// <param name="fileSystem">Instance of the <see cref="IFileSystem"/> interface.</param>
    /// <param name="libraryManager">Instance of the <see cref="ILibraryManager"/> interface.</param>
    /// <param name="externalDataManager">Instance of the <see cref="IExternalDataManager"/> interface.</param>
    /// <param name="itemRepository">Instance of the <see cref="IItemRepository"/> interface.</param>
    /// <param name="imageProcessor">Instance of the <see cref="IImageProcessor"/> interface.</param>
    public BoxSetMetadataService(
        IServerConfigurationManager serverConfigurationManager,
        ILogger<BoxSetMetadataService> logger,
        IProviderManager providerManager,
        IFileSystem fileSystem,
        ILibraryManager libraryManager,
        IExternalDataManager externalDataManager,
        IItemRepository itemRepository,
        IImageProcessor imageProcessor)
        : base(serverConfigurationManager, logger, providerManager, fileSystem, libraryManager, externalDataManager, itemRepository)
    {
        _imageProcessor = imageProcessor;
    }

    /// <inheritdoc />
    protected override bool EnableUpdatingGenresFromChildren => true;

    /// <inheritdoc />
    protected override bool EnableUpdatingOfficialRatingFromChildren => true;

    /// <inheritdoc />
    protected override bool EnableUpdatingStudiosFromChildren => true;

    /// <inheritdoc />
    public override async Task<ItemUpdateType> RefreshMetadata(BaseItem item, MetadataRefreshOptions refreshOptions, CancellationToken cancellationToken)
    {
        var boxSet = (BoxSet)item;
        var folder = boxSet.GetInternalMetadataPath();
        var cover = boxSet.GetImageInfo(ImageType.Primary, 0);
        var isOwn = BoxSetCover.IsOwn(cover, folder);
        var isGenerated = BoxSetCover.IsGenerated(cover, folder);
        var ownFolder = FindOwnFolder(boxSet);

        var isRemoved = false;

        // A generated cover must not keep the image providers from looking for a real one,
        // and neither must the copy of a poster that is gone
        if ((isGenerated && refreshOptions.ImageRefreshMode == MetadataRefreshMode.FullRefresh)
            || (isOwn && BoxSetFolder.FindPoster(ownFolder) is null))
        {
            boxSet.RemoveImage(cover!);
            isRemoved = true;
        }

        var landscape = boxSet.GetImageInfo(ImageType.Thumb, 0);
        var isLandscapeGenerated = BoxSetCover.IsGenerated(landscape, folder);
        if (isLandscapeGenerated && refreshOptions.ImageRefreshMode == MetadataRefreshMode.FullRefresh)
        {
            boxSet.RemoveImage(landscape!);
            isRemoved = true;
        }

        var ownBackground = boxSet.GetImages(ImageType.Backdrop).FirstOrDefault(i => BoxSetCover.IsOwn(i, folder));
        if (ownBackground is not null && BoxSetFolder.FindBackground(ownFolder) is null)
        {
            boxSet.RemoveImage(ownBackground);
            isRemoved = true;
        }

        var updateType = await base.RefreshMetadata(item, refreshOptions, cancellationToken).ConfigureAwait(false);

        try
        {
            // Without a replacement nothing else would save that the image is gone
            var change = isRemoved ? ItemUpdateType.ImageUpdate : ItemUpdateType.None;
            var children = new Lazy<IReadOnlyList<BaseItem>>(() => boxSet.GetLinkedChildren());

            var ownPoster = BoxSetCover.CopyOwn(BoxSetFolder.FindPoster(ownFolder), folder);
            if (ownPoster is null
                ? BoxSetCover.Update(boxSet, () => children.Value, folder, _imageProcessor)
                : BoxSetCover.Set(boxSet, ownPoster))
            {
                change |= ItemUpdateType.ImageUpdate;
            }

            var background = BoxSetCover.CopyOwn(BoxSetFolder.FindBackground(ownFolder), folder);
            if (background is not null && BoxSetCover.SetBackground(boxSet, background))
            {
                change |= ItemUpdateType.ImageUpdate;
            }

            if (BoxSetCover.UpdateLandscape(boxSet, () => children.Value, folder, _imageProcessor))
            {
                change |= ItemUpdateType.ImageUpdate;
            }

            var (sortTitle, plot) = ReadOwnNfo(ownFolder);
            if (!TagCollection.IsPath(boxSet.Path))
            {
                sortTitle ??= BoxSetCover.Order(children.Value).FirstOrDefault(i => SortTitle.IsOwn(i, ServerConfigurationManager.Configuration))?.ForcedSortName;
            }

            if (!string.Equals(boxSet.DefaultSortName, sortTitle, StringComparison.Ordinal))
            {
                boxSet.DefaultSortName = sortTitle;
                change |= ItemUpdateType.MetadataImport;
            }

            if (plot is not null && !string.Equals(boxSet.Overview, plot, StringComparison.Ordinal))
            {
                boxSet.Overview = plot;
                change |= ItemUpdateType.MetadataImport;
            }

            // Only now, because the saved metadata of the collection has the old date
            if (!boxSet.IsLocked && boxSet.UpdateDate(children.Value))
            {
                change |= ItemUpdateType.MetadataDownload;
            }

            if (change != ItemUpdateType.None)
            {
                await boxSet.UpdateToRepositoryAsync(change, cancellationToken).ConfigureAwait(false);
                updateType |= change;
            }

            if (isOwn || isGenerated || isLandscapeGenerated || ownBackground is not null)
            {
                BoxSetCover.DeleteUnused(boxSet, folder);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error updating cover and sort name of collection {Name}", boxSet.Name);
        }

        return updateType;
    }

    private string? FindOwnFolder(BoxSet item)
    {
        try
        {
            return BoxSetFolder.Find(Environment.GetEnvironmentVariable(BoxSetFolder.PathVariable), item.Name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Logger.LogError(ex, "Error reading the folder of collection {Name}", item.Name);
            return null;
        }
    }

    private (string? SortTitle, string? Plot) ReadOwnNfo(string? folder)
    {
        try
        {
            return BoxSetFolder.ReadNfo(folder);
        }
        catch (XmlException ex)
        {
            Logger.LogError(ex, "Invalid collection.nfo in {Folder}", folder);
            return (null, null);
        }
    }

    /// <inheritdoc />
    protected override IReadOnlyList<BaseItem> GetChildrenForMetadataUpdates(BoxSet item)
    {
        return item.GetLinkedChildren();
    }

    /// <inheritdoc />
    protected override void MergeData(MetadataResult<BoxSet> source, MetadataResult<BoxSet> target, MetadataField[] lockedFields, bool replaceData, bool mergeMetadataSettings)
    {
        base.MergeData(source, target, lockedFields, replaceData, mergeMetadataSettings);

        var sourceItem = source.Item;
        var targetItem = target.Item;

        if (mergeMetadataSettings)
        {
            // Only merge LinkedChildren from metadata for external collections (not managed by Jellyfin).
            // For internal collections, the database LinkedChildren table is the source of truth.
            var targetPath = targetItem.Path;
            if (!string.IsNullOrEmpty(targetPath)
                && !FileSystem.ContainsSubPath(ServerConfigurationManager.ApplicationPaths.DataPath, targetPath))
            {
#pragma warning disable CS0618 // Type or member is obsolete - fallback for legacy path-based dedup
                targetItem.LinkedChildren = sourceItem.LinkedChildren.Concat(targetItem.LinkedChildren)
                    .DistinctBy(i => i.ItemId.HasValue && !i.ItemId.Value.Equals(Guid.Empty) ? i.ItemId.Value.ToString() : i.Path ?? string.Empty)
                    .ToArray();
#pragma warning restore CS0618
            }
        }
    }

    /// <inheritdoc />
    protected override ItemUpdateType BeforeSaveInternal(BoxSet item, bool isFullRefresh, ItemUpdateType updateType)
    {
        var updatedType = base.BeforeSaveInternal(item, isFullRefresh, updateType);

        var libraryFolderIds = item.GetLibraryFolderIds();

        var itemLibraryFolderIds = item.LibraryFolderIds;
        if (itemLibraryFolderIds is null || !libraryFolderIds.SequenceEqual(itemLibraryFolderIds))
        {
            item.LibraryFolderIds = libraryFolderIds;
            updatedType |= ItemUpdateType.MetadataImport;
        }

        return updatedType;
    }
}
