using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Enums;
using MediaBrowser.Controller.Drawing;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using MediaBrowser.Providers.BoxSets;

namespace MediaBrowser.Providers.Folders;

/// <summary>
/// The generated cover of a folder: a collage of the first titles in it.
/// </summary>
public static class FolderCover
{
    // More than the cover shows, as several of them may be editions of one title
    private const int MaxTitles = 24;

    /// <summary>
    /// Gets the kinds of titles to show on the cover. Only libraries with upright covers qualify.
    /// </summary>
    /// <param name="libraryManager">Instance of the <see cref="ILibraryManager"/> interface.</param>
    /// <param name="item">The item.</param>
    /// <returns>The kinds of titles, empty if the item is no plain folder of such a library.</returns>
    public static IReadOnlyList<BaseItemKind> GetTitleKinds(ILibraryManager libraryManager, BaseItem item)
    {
        if (item.GetType() != typeof(Folder) || item.IsTopParent)
        {
            return [];
        }

        return libraryManager.GetContentType(item) switch
        {
            CollectionType.books => [BaseItemKind.Book, BaseItemKind.AudioBook],
            CollectionType.movies => [BaseItemKind.Movie],
            CollectionType.tvshows => [BaseItemKind.Series],
            _ => []
        };
    }

    /// <summary>
    /// Creates or updates the cover, unless the folder has a real one.
    /// </summary>
    /// <param name="libraryManager">Instance of the <see cref="ILibraryManager"/> interface.</param>
    /// <param name="imageProcessor">Instance of the <see cref="IImageProcessor"/> interface.</param>
    /// <param name="item">The item.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the cover changed.</returns>
    public static async Task<bool> UpdateAsync(ILibraryManager libraryManager, IImageProcessor imageProcessor, BaseItem item, CancellationToken cancellationToken)
    {
        var kinds = GetTitleKinds(libraryManager, item);
        if (kinds.Count == 0 || item is not Folder folder)
        {
            return false;
        }

        var path = folder.GetInternalMetadataPath();
        var titles = libraryManager.GetItemList(new InternalItemsQuery
        {
            Parent = folder,
            Recursive = true,
            IncludeItemTypes = [.. kinds],
            ImageTypes = [ImageType.Primary],
            OrderBy = [(ItemSortBy.SortName, SortOrder.Ascending)],
            // The title a former version copied the cover from can be any of them
            Limit = BoxSetCover.MayBeFormerCopy(folder, path) ? null : MaxTitles,
            DtoOptions = new DtoOptions(true)
        });

        if (!BoxSetCover.UpdateFolder(folder, titles, path, imageProcessor))
        {
            return false;
        }

        await folder.UpdateToRepositoryAsync(ItemUpdateType.ImageUpdate, cancellationToken).ConfigureAwait(false);
        BoxSetCover.DeleteUnused(folder, path);
        return true;
    }
}
