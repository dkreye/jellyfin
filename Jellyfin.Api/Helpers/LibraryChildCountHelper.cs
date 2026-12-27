using System;
using System.Collections.Generic;
using System.Linq;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Entities;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Playlists;
using MediaBrowser.Model.Dto;

namespace Jellyfin.Api.Helpers;

/// <summary>
/// Child counts of collections and playlists that are listed for a single library.
/// </summary>
public static class LibraryChildCountHelper
{
    /// <summary>
    /// Replaces the child count of every listed collection by the number of its items that belong to the library.
    /// </summary>
    /// <param name="libraryManager">Instance of the <see cref="ILibraryManager"/> interface.</param>
    /// <param name="items">The listed items.</param>
    /// <param name="dtos">The dtos of the listed items.</param>
    /// <param name="libraryId">The id of the library the items were listed for.</param>
    /// <param name="user">The user.</param>
    public static void Apply(
        ILibraryManager libraryManager,
        IReadOnlyList<BaseItem> items,
        IReadOnlyList<BaseItemDto> dtos,
        Guid libraryId,
        User? user)
    {
        var childIds = new Dictionary<Guid, Guid[]>();
        foreach (var folder in GetWithLinks(libraryManager, items))
        {
            childIds[folder.Id] = folder.LinkedChildren
                .Where(i => i.ItemId.HasValue)
                .Select(i => i.ItemId!.Value)
                .Distinct()
                .ToArray();
        }

        var allChildIds = childIds.Values.SelectMany(i => i).Distinct().ToArray();
        if (allChildIds.Length == 0)
        {
            return;
        }

        // Same query as for the contents of a collection within a library, so both agree
        var idsInLibrary = libraryManager.GetItemList(new InternalItemsQuery(user)
        {
            ItemIds = allChildIds,
            ParentId = libraryId,
            Recursive = true,
            CollapseBoxSetItems = false,
            DtoOptions = new DtoOptions(false) { EnableImages = false }
        }).Select(i => i.Id).ToHashSet();

        foreach (var dto in dtos)
        {
            if (childIds.TryGetValue(dto.Id, out var ids) && ids.Length > 0)
            {
                dto.ChildCount = ids.Count(idsInLibrary.Contains);
            }
        }
    }

    // A listing of movies that are grouped into collections comes without the links of the collections
    private static IEnumerable<Folder> GetWithLinks(ILibraryManager libraryManager, IReadOnlyList<BaseItem> items)
    {
        var folders = items.Where(i => i is BoxSet or Playlist).Cast<Folder>().ToLookup(i => i.LinkedChildrenLoaded);
        var missingIds = folders[false].Select(i => i.Id).ToArray();
        if (missingIds.Length == 0)
        {
            return folders[true];
        }

        return folders[true].Concat(libraryManager.GetItemList(new InternalItemsQuery
        {
            ItemIds = missingIds,
            IncludeItemTypes = [BaseItemKind.BoxSet, BaseItemKind.Playlist],
            CollapseBoxSetItems = false,
            DtoOptions = new DtoOptions(false) { EnableImages = false }
        }).OfType<Folder>());
    }
}
