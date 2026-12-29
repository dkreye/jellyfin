using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Enums;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Persistence;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Configuration;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.IO;
using Microsoft.Extensions.Logging;

namespace Emby.Server.Implementations.Library.Validators;

/// <summary>
/// Class CollectionPostScanTask.
/// </summary>
public class CollectionPostScanTask : ILibraryPostScanTask
{
    private readonly ILibraryManager _libraryManager;
    private readonly ICollectionManager _collectionManager;
    private readonly IProviderManager _providerManager;
    private readonly IItemPersistenceService _persistenceService;
    private readonly IFileSystem _fileSystem;
    private readonly ILogger<CollectionPostScanTask> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CollectionPostScanTask" /> class.
    /// </summary>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="collectionManager">The collection manager.</param>
    /// <param name="providerManager">The provider manager.</param>
    /// <param name="persistenceService">The persistence service.</param>
    /// <param name="fileSystem">The file system.</param>
    /// <param name="logger">The logger.</param>
    public CollectionPostScanTask(
        ILibraryManager libraryManager,
        ICollectionManager collectionManager,
        IProviderManager providerManager,
        IItemPersistenceService persistenceService,
        IFileSystem fileSystem,
        ILogger<CollectionPostScanTask> logger)
    {
        _libraryManager = libraryManager;
        _collectionManager = collectionManager;
        _providerManager = providerManager;
        _persistenceService = persistenceService;
        _fileSystem = fileSystem;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool RunAfterLibraryRefresh => true;

    /// <summary>
    /// Runs the specified progress.
    /// </summary>
    /// <param name="progress">The progress.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Task.</returns>
    public async Task Run(IProgress<double> progress, CancellationToken cancellationToken)
    {
        var collectionSources = new Dictionary<string, CollectionSource>(StringComparer.OrdinalIgnoreCase);
        var tagSources = new Dictionary<string, HashSet<Guid>>(StringComparer.OrdinalIgnoreCase);
        var formerItems = new List<BaseItem>();

        foreach (var library in _libraryManager.RootFolder.Children)
        {
            // Unlike upstream AutomaticallyAddToCollection only is about the collections of TMDb
            var options = _libraryManager.GetLibraryOptions(library);

            AddItems(library, BaseItemKind.Movie, options, collectionSources, tagSources, formerItems);
            AddItems(library, BaseItemKind.Series, options, collectionSources, tagSources, formerItems);
        }

        var numComplete = 0;
        var count = collectionSources.Count;

        var allBoxSets = _libraryManager.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = [BaseItemKind.BoxSet],
            CollapseBoxSetItems = false,
            Recursive = true
        }).ToLookup(i => TagCollection.IsPath(i.Path));
        var boxSets = allBoxSets[false].ToList();

        await UpdateTagCollectionsAsync(tagSources, allBoxSets[true].OfType<BoxSet>().ToList(), cancellationToken).ConfigureAwait(false);
        await RemoveFormerItemsAsync(collectionSources, formerItems, boxSets, cancellationToken).ConfigureAwait(false);

        foreach (var (collectionName, source) in collectionSources)
        {
            var itemIds = source.ItemIds;
            try
            {
                var boxSet = Find(boxSets, collectionName);
                if (boxSet is null)
                {
                    if (itemIds.Count >= source.MinSize)
                    {
                        var options = new CollectionCreationOptions
                        {
                            Name = collectionName,
                        };
                        options.TrySetProviderId(MetadataProvider.Tmdb, source.TmdbId);
                        boxSet = await _collectionManager.CreateCollectionAsync(options).ConfigureAwait(false);

                        await _collectionManager.AddToCollectionAsync(boxSet.Id, itemIds, false).ConfigureAwait(false);
                    }
                }
                else if (GetSize(boxSet, itemIds) < source.MinSize)
                {
                    _logger.LogInformation("Deleting collection {Name}, it has less than {Count} items", boxSet.Name, source.MinSize);
                    _libraryManager.DeleteItem(boxSet, new DeleteOptions { DeleteFileLocation = true });
                    boxSets.Remove(boxSet);
                }
                else
                {
                    await UpdateNameAndTmdbIdAsync(boxSet.Id, collectionName, source, cancellationToken).ConfigureAwait(false);
                    await _collectionManager.AddToCollectionAsync(boxSet.Id, itemIds, false).ConfigureAwait(false);
                }

                numComplete++;
                double percent = numComplete;
                percent /= count;
                percent *= 100;

                progress.Report(percent);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing {CollectionName} with {@ItemIds}", collectionName, itemIds);
            }
        }

        // The date of an item may be another one now
        foreach (var id in allBoxSets.SelectMany(i => i).Select(i => i.Id))
        {
            if (_libraryManager.GetItemById(id) is BoxSet { IsLocked: false } boxSet && boxSet.UpdateDate(boxSet.GetLinkedChildren()))
            {
                await boxSet.UpdateToRepositoryAsync(ItemUpdateType.MetadataDownload, cancellationToken).ConfigureAwait(false);
            }
        }

        progress.Report(100);
    }

    private void AddItems(BaseItem library, BaseItemKind kind, LibraryOptions options, Dictionary<string, CollectionSource> sources, Dictionary<string, HashSet<Guid>> tagSources, List<BaseItem> formerItems)
    {
        var startIndex = 0;
        var pagesize = 1000;

        while (true)
        {
            var items = _libraryManager.GetItemList(new InternalItemsQuery
            {
                IncludeItemTypes = [kind],
                IsVirtualItem = false,
                OrderBy = [(ItemSortBy.SortName, SortOrder.Ascending)],
                Parent = library,
                StartIndex = startIndex,
                Limit = pagesize,
                Recursive = true
            });

            foreach (var item in items)
            {
                if (item is not Video { PrimaryVersionId: not null })
                {
                    CollectionSource.Add(sources, item, options.AutomaticallyAddToCollection, options.MinCollectionSize);
                    CollectionSource.AddTags(tagSources, item);

                    if (item is IHasNfoCollections { FormerCollectionNames.Length: > 0 })
                    {
                        formerItems.Add(item);
                    }
                }
            }

            if (items.Count < pagesize)
            {
                break;
            }

            startIndex += pagesize;
        }
    }

    private async Task UpdateTagCollectionsAsync(Dictionary<string, HashSet<Guid>> sources, List<BoxSet> boxSets, CancellationToken cancellationToken)
    {
        foreach (var (tag, itemIds) in sources)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var folderName = _fileSystem.GetValidFilename(tag) + TagCollection.PathSuffix;
            try
            {
                TagCollection.TryGetName(tag, out var name);
                var boxSet = boxSets.FirstOrDefault(i => string.Equals(Path.GetFileName(i.Path), folderName, StringComparison.OrdinalIgnoreCase));
                if (boxSet is null)
                {
                    boxSet = await _collectionManager.CreateCollectionAsync(new CollectionCreationOptions { Name = name, FolderName = folderName }).ConfigureAwait(false);
                }
                else
                {
                    boxSets.Remove(boxSet);

                    if (!boxSet.IsLocked && !string.Equals(boxSet.Name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        boxSet.Name = name;
                        await boxSet.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
                    }

                    // An item leaves the collection with its tag
                    var staleIds = boxSet.GetLinkedChildren().Select(i => i.Id).Where(i => !itemIds.Contains(i)).ToList();
                    if (staleIds.Count > 0)
                    {
                        await _collectionManager.RemoveFromCollectionAsync(boxSet.Id, staleIds).ConfigureAwait(false);
                    }
                }

                await _collectionManager.AddToCollectionAsync(boxSet.Id, itemIds, false).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing the collection of tag {Tag}", tag);
            }
        }

        foreach (var boxSet in boxSets)
        {
            _logger.LogInformation("Deleting collection {Name}, its tag is not used any more", boxSet.Name);
            _libraryManager.DeleteItem(boxSet, new DeleteOptions { DeleteFileLocation = true });
        }
    }

    private async Task RemoveFormerItemsAsync(Dictionary<string, CollectionSource> sources, List<BaseItem> items, List<BaseItem> boxSets, CancellationToken cancellationToken)
    {
        var failedNames = new HashSet<string>();
        foreach (var (name, itemIds) in CollectionSource.GetFormer(sources, items))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (Find(boxSets, name) is not { } boxSet)
            {
                continue;
            }

            try
            {
                var childIds = boxSet.GetLinkedChildren().Select(i => i.Id).ToList();
                var formerIds = childIds.Where(itemIds.Contains).ToList();
                if (formerIds.Count == 0)
                {
                    continue;
                }

                if (formerIds.Count == childIds.Count && !sources.ContainsKey(name))
                {
                    _logger.LogInformation("Deleting collection {Name}, no NFO names it any more", name);
                    _libraryManager.DeleteItem(boxSet, new DeleteOptions { DeleteFileLocation = true });
                    boxSets.Remove(boxSet);
                }
                else
                {
                    await _collectionManager.RemoveFromCollectionAsync(boxSet.Id, formerIds).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing items from collection {Name}", name);
                failedNames.Add(name);
            }
        }

        // The items in the cache are other instances, and would bring the notes back when they are saved
        var storedItems = items.Select(i => _libraryManager.GetItemById(i.Id)).OfType<BaseItem>().ToList();
        foreach (var item in storedItems.OfType<IHasNfoCollections>())
        {
            item.FormerCollectionNames = item.FormerCollectionNames.Where(failedNames.Contains).ToArray();
        }

        if (storedItems.Count > 0)
        {
            // Unlike an update this keeps the date of the last save, which must not hide a later change of the NFO
            _persistenceService.SaveItems(storedItems, cancellationToken);
        }
    }

    // Items may just have left it, which only the instance in the cache knows. Those added by hand count as well.
    private int GetSize(BoxSet boxSet, IEnumerable<Guid> itemIds)
        => (_libraryManager.GetItemById(boxSet.Id) as BoxSet ?? boxSet).GetLinkedChildren().Select(i => i.Id).Union(itemIds).Count();

    private BoxSet? Find(List<BaseItem> boxSets, string collectionName)
        => (boxSets.FirstOrDefault(b => b?.Name == collectionName)
            ?? boxSets.FirstOrDefault(b => string.Equals(b?.Name, collectionName, StringComparison.OrdinalIgnoreCase))
            ?? boxSets.FirstOrDefault(b => IsFolderOf(b, collectionName))) as BoxSet;

    // Former versions let TMDb rename a collection, which then was not found by its name any more
    private bool IsFolderOf(BaseItem? boxSet, string collectionName)
        => string.Equals(Path.GetFileName(boxSet?.Path), _fileSystem.GetValidFilename(collectionName) + " [boxset]", StringComparison.Ordinal);

    private async Task UpdateNameAndTmdbIdAsync(Guid id, string name, CollectionSource source, CancellationToken cancellationToken)
    {
        if (_libraryManager.GetItemById(id) is not BoxSet boxSet || boxSet.IsLocked)
        {
            return;
        }

        if (!string.Equals(boxSet.Name, name, StringComparison.Ordinal) && !boxSet.LockedFields.Contains(MetadataField.Name))
        {
            boxSet.Name = name;
            await boxSet.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
        }

        if (boxSet.IsUnmatched)
        {
            return;
        }

        var currentId = boxSet.GetProviderId(MetadataProvider.Tmdb);
        var tmdbId = source.TmdbId;
        if (string.Equals(currentId ?? string.Empty, tmdbId ?? string.Empty, StringComparison.Ordinal))
        {
            return;
        }

        var hasOtherId = !string.IsNullOrEmpty(currentId);
        if (hasOtherId && !source.IsAuthoritative)
        {
            return;
        }

        _logger.LogInformation("TMDb id of collection {Name} changes from {OldId} to {NewId}", boxSet.Name, currentId, tmdbId);
        if (string.IsNullOrEmpty(tmdbId))
        {
            boxSet.RemoveProviderId(MetadataProvider.Tmdb);
        }
        else
        {
            boxSet.SetProviderId(MetadataProvider.Tmdb, tmdbId);
        }

        // Images and overview of the other id are those of another collection
        if (hasOtherId)
        {
            boxSet.Overview = null;
        }

        await boxSet.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
        _providerManager.QueueRefresh(
            boxSet.Id,
            new MetadataRefreshOptions(new DirectoryService(_fileSystem))
            {
                MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                ImageRefreshMode = MetadataRefreshMode.FullRefresh,
                ReplaceAllImages = hasOtherId,
                RemoveOldMetadata = hasOtherId,
                ForceSave = true
            },
            RefreshPriority.High);
    }
}
